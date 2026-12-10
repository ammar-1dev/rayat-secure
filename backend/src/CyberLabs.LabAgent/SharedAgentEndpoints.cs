using System.Collections.Concurrent;
using CyberLabs.Domain;
namespace CyberLabs.LabAgent;

public sealed partial class AgentEngine {
 readonly ConcurrentDictionary<string,SharedControlReply> sharedJobs=new();
 public object SharedInventory()=>new{runtime=Provider.Shared.Inventory(),sessions=sessions.Values.Where(s=>Template(s).Runtime==CatalogRules.Runtime&&!ManagedRules.Terminal(s.State)).Select(s=>new{s.Id,s.Template,state=Status(s.Id).State,s.ReadyAt,s.ExpiresAt,preview=s.PreviewOwner!=Guid.Empty}).ToArray(),jobs=sharedJobs.Values.ToArray()};
 public async Task<SharedControlReply> ControlShared(string machine,string? target,SharedControlRequest request){
  if(!Options.SharedEnabled||request.Action is not("start" or "stop" or "rebuild" or "drain" or "admit")||target!=null&&request.Action=="rebuild")throw new InvalidOperationException("SHARED_ACTION_REJECTED");
  var definition=Options.SharedMachines.Single(m=>m.Id==machine);
  if(target!=null&&!Options.Templates.Any(t=>Provider.Shared.Matches(t,machine,target)))throw new KeyNotFoundException();
  var job=machine+":"+(target??"*");
  await gate.WaitAsync();try{
   if(sharedJobs.Any(p=>p.Key.StartsWith(machine+":",StringComparison.Ordinal)&&p.Value.State=="Busy"))throw new InvalidOperationException("MACHINE_OPERATION_ALREADY_RUNNING");
   if(request.Action is "drain" or "admit"){await Provider.Shared.SetAdmission(machine,target,request.Action=="drain");var done=new SharedControlReply(job,"Done",request.Action=="drain"?"مُنعت الجلسات الجديدة فقط؛ وصول الجلسات القائمة وأوقاتها لم يتغيرا.":"رُفع منع القبول فقط؛ التشغيل والصيانة والموعد الأصلي لم تتغير.");sharedJobs[job]=done;return done;}
   if(request.Action=="start")RequireSharedCapacity(machine);
   var affected=sessions.Values.Where(s=>!ManagedRules.Terminal(s.State)&&Provider.Shared.Matches(Template(s),machine,target)).ToArray();
   if(request.Action!="start"&&affected.Length>0&&!request.Force)throw new InvalidOperationException("ACTIVE_STUDENTS_REQUIRE_EXPLICIT_FORCE");
   if(request.Action!="start"){
    await Provider.Shared.SetBlocked(machine,target,true);
    foreach(var s in affected){s.State="Stopping";Revoke(s);s.Revision++;if(startupTokens.TryGetValue(s.Id,out var token))token.Cancel();await store.Save(s);}
   }
   var reply=new SharedControlReply(job,"Busy","سُجل الإجراء؛ راقب التأكيد ولا تعتبره مكتملًا بعد.");sharedJobs[job]=reply;
   _=Task.Run(async()=>{
    try{
     if(request.Action!="start")foreach(var s in affected)await Stop(s.Id,s.Revision);
     await Provider.Shared.Operate(machine,target,request.Action,CancellationToken.None);
     sharedJobs[job]=new(job,"Done","أكد العامل تنفيذ الإجراء.");
    }catch{sharedJobs[job]=new(job,"Failed","تعذر التأكيد؛ الوصول محجوب والموارد تحتاج مراجعة.");}
   });return reply;
  }finally{gate.Release();}
 }
 public async Task<AgentStatus> StartPreview(SharedPreviewRequest request){
  if(request.OwnerId==Guid.Empty||sessions.ContainsKey(request.Id))throw new InvalidOperationException("INVALID_PREVIEW");
  var target=Options.Templates.Single(t=>t.Id==request.Template&&t.Runtime==CatalogRules.Runtime);
  var result=await Start(new(request.Id,target.Id,target.Fingerprint,[],10,DateTime.UtcNow.AddMinutes(10),0));
  await gate.WaitAsync();try{var s=Find(request.Id);s.PreviewOwner=request.OwnerId;await store.Save(s);}finally{gate.Release();}
  return result;
 }
 public async Task<AgentStatus> PreviewStatus(Guid id,SharedPreviewOpen request){
  var s=Find(id);if(request.OwnerId==Guid.Empty||s.PreviewOwner!=request.OwnerId)throw new InvalidOperationException("PREVIEW_OWNER_REQUIRED");
  if(s.State=="Ready")await Authorize(id,new([request.Family]));return Status(id);
 }
 public async Task<AgentGrant> OpenPreview(Guid id,SharedPreviewOpen request){
  var s=Find(id);if(request.OwnerId==Guid.Empty||s.PreviewOwner!=request.OwnerId||s.HardDeadline<=DateTime.UtcNow)throw new InvalidOperationException("PREVIEW_OWNER_OR_DEADLINE");
  if(s.State=="Prepared"){var ready=s.ReadyAt??DateTime.UtcNow;await Activate(id,new(ready,ManagedRules.Deadline(ready,10,s.HardDeadline),s.Revision));}
  return await Grant(id,new(request.Family));
 }
}
public static class SharedAgentEndpoints {
 public static void Map(WebApplication app){
  app.MapGet("/control/shared/registration",(SharedRegistry registry)=>registry.Inventory());
  app.MapPost("/control/shared/machines",(SharedMachineRegistration request,SharedRegistry registry,AgentEngine engine)=>registry.RegisterMachine(request,engine));
  app.MapPost("/control/shared/targets",(SharedTargetRegistration request,SharedRegistry registry,AgentEngine engine)=>registry.RegisterTarget(request,engine));
  app.MapGet("/control/shared/inventory",(AgentEngine engine)=>engine.SharedInventory());
  app.MapPost("/control/shared/machines/{id}/actions",(string id,SharedControlRequest request,AgentEngine engine)=>engine.ControlShared(id,null,request));
  app.MapPost("/control/shared/targets/{id}/actions",(string id,SharedControlRequest request,AgentEngine engine)=>{var target=engine.Options.Templates.Single(t=>t.Id==id&&t.Runtime==CatalogRules.Runtime);return engine.ControlShared(target.MachineId,id,request);});
  app.MapPost("/control/shared/preview",(SharedPreviewRequest request,AgentEngine engine)=>engine.StartPreview(request));
  app.MapPost("/control/shared/preview/{id:guid}/status",(Guid id,SharedPreviewOpen request,AgentEngine engine)=>engine.PreviewStatus(id,request));
  app.MapPost("/control/shared/preview/{id:guid}/open",(Guid id,SharedPreviewOpen request,AgentEngine engine)=>engine.OpenPreview(id,request));
 }
}
