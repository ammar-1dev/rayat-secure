namespace CyberLabs.Domain;

/// <summary>An immutable authored exercise version. Runtime paths and control credentials never belong here.</summary>
public class EnvironmentExercise : Entity {
 public Guid FamilyId {get;set;}
 public int Version {get;set;}=1;
 public string Name {get;set;}="";
 public string Description {get;set;}="";
 public Guid TemplateId {get;set;}
 public Guid OwnerId {get;set;}
 public string FlagsJson {get;set;}="[]";
 public string Verifier {get;set;}="";
 public bool Active {get;set;}=true;
}
public class CatalogTaskChoice {
 public string Verifier {get;set;}="";
 public Guid ExerciseId {get;set;}
 public Guid TemplateId {get;set;}
 public int Version {get;set;}
 public string Title {get;set;}="";
 public string Description {get;set;}="";
 public List<TaskFlagObjective> Flags {get;set;}=[];
}
public static class CatalogRules {
 public const string Runtime="VmwareShared";
 public static bool Shared(Section section)=>section.TaskMode=="ManagedEnvironment"&&section.Managed.Shared;
 public static IEnumerable<string> Validate(Section s,bool publish){
  var errors=new List<string>();void C(bool valid,string message){if(!valid)errors.Add(message);}
  C(s.Type=="Task","تمارين الكتالوج تخص قسم المهمة فقط.");
  var choices=s.Managed.Choices;
  C(s.Flags.Count==0&&s.TaskVariants.Count==0&&s.TemplateAssetId==null&&s.Managed.TemplateIds.Count==0,"لا تخلط فلاغات عامة أو روابط/ملفات مع تمارين الكتالوج.");
  C(!s.Managed.AllowReset,"إعادة ضبط الهدف المشترك للطالب غير مسموحة؛ الصيانة من الإدارة فقط.");
  C(choices.Count<=30&&(!publish||choices.Count>0),"اختر من 1 إلى 30 تمرينًا جاهزًا.");
  C(choices.Select(x=>x.ExerciseId).Distinct().Count()==choices.Count&&choices.All(x=>x.ExerciseId!=Guid.Empty),"تمرين فارغ أو مكرر في مجموعة البدائل.");
  foreach(var choice in choices){
   C(choice.Verifier.Length==64&&choice.Verifier.All(Uri.IsHexDigit)&&choice.TemplateId!=Guid.Empty&&choice.Version>0&&choice.Title.Trim().Length is >0 and <=160&&choice.Description.Length<=20000,"بيانات إصدار التمرين غير مكتملة.");
   var copy=new Section{Type="Task",TaskMode="Static",Flags=choice.Flags,Points=s.Points,Practice=s.Practice,MinimumFlags=s.MinimumFlags,SequentialFlags=s.SequentialFlags};
   errors.AddRange(ManagedRules.Validate(copy,publish));
   C(choice.Flags.All(f=>f.CatalogSourceId!=Guid.Empty)&&choice.Flags.Select(f=>f.CatalogSourceId).Distinct().Count()==choice.Flags.Count,"معرف الفلاغ في البنك فارغ أو مكرر.");
   C(choice.Flags.All(f=>f.NewFlag==null),"لا تحفظ قيم فلاغات صريحة داخل اللاب؛ اخترها من البنك.");
  }
  C(s.Managed.Minutes is >=1 and <=1440,"مدة الوصول من دقيقة إلى 1440 دقيقة.");
  C(s.Managed.Distribution is "Random" or "Balanced","نوع توزيع الأهداف غير صالح.");
  return errors;
 }
 public static CatalogTaskChoice? Assigned(ManagedLabSession? session)=>session?.CatalogExerciseId!=null?Json.Read<CatalogTaskChoice>(session.ExerciseSnapshot):null;
 public static Guid ObjectiveId(Guid section,Guid exercise,Guid source)=>new(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes("catalog-r16:"+section.ToString("N")+":"+exercise.ToString("N")+":"+source.ToString("N"))).AsSpan(0,16));
 public static CatalogTaskChoice Snapshot(EnvironmentExercise source,IEnumerable<TaskFlagObjective> selected){
  var flags=Json.Read<List<TaskFlagObjective>>(source.FlagsJson);
  var requested=selected.ToList();
  Rules.Require(requested.Count is >=1 and <=20&&requested.Select(f=>f.CatalogSourceId==Guid.Empty?f.Id:f.CatalogSourceId).Distinct().Count()==requested.Count,"اختر فلاغات مختلفة من التمرين.");
  var result=new CatalogTaskChoice{ExerciseId=source.Id,TemplateId=source.TemplateId,Version=source.Version,Title=source.Name,Description=source.Description,Verifier=source.Verifier};
  foreach(var pick in requested.OrderBy(p=>flags.FindIndex(f=>f.Id==(p.CatalogSourceId==Guid.Empty?p.Id:p.CatalogSourceId)))){
   var sourceId=pick.CatalogSourceId==Guid.Empty?pick.Id:pick.CatalogSourceId;
   var original=flags.SingleOrDefault(f=>f.Id==sourceId)??throw new DomainError("CATALOG_FLAG_NOT_FOUND","فلاغ غير تابع لهذا الإصدار.",409);
   Rules.Require(pick.Points>=0&&pick.Points==decimal.Round(pick.Points,2),"نقاط الفلاغ غير صالحة.");
   result.Flags.Add(new(){Id=original.Id,CatalogSourceId=original.Id,Key=original.Key,Title=original.Title,Question=original.Question,FlagHash=original.FlagHash,FlagHint=original.FlagHint,Points=pick.Points,Required=pick.Required});
  }
  return result;
 }
}

public record SharedMachineInfo(string Id,string Name,string State,string Detail,string[] Targets,int MemoryMiB,int Cpu,bool Blocked,bool AdmissionBlocked=false);
public record SharedTargetInfo(string Id,string Name,string MachineId,string State,string Detail,bool Web,int[] Ports,bool Blocked,bool IndependentControl=false,bool AdmissionBlocked=false);
public record SharedControlRequest(string Action,bool Force=false);
public record SharedControlReply(string Id,string State,string Detail);

public record SharedPreviewRequest(Guid Id,string Template,Guid OwnerId);
public record SharedPreviewOpen(Guid OwnerId,Guid Family);

public record SharedCandidate(string Id,string Name,int MemoryMiB,int Cpu);
public record SharedMachineRegistration(string Id,string Name,string CandidateId,string Network,string GuestUser,string GuestPassword,bool ConfirmOfflinePreparedIsolated);
public record SharedTargetRegistration(string Id,string Name,string MachineId,string ServiceId,int[] TcpPorts,int WebPort,int ReadyTcpPort,string HealthPath,string HealthContains,string[] FlagKeys,bool ConfirmPrepared);
