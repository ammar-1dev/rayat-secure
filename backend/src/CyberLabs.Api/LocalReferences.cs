using System.Collections.Concurrent;
using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Channels;
using System.Threading.RateLimiting;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace CyberLabs.Api;

/// <summary>Private PDF worker entry. Invoked BEFORE web configuration, authentication or database initialization.</summary>
public static class ReferencePdfExtraction {
 public static async Task Run(string input,string output) {
  try{
   if(new FileInfo(input).Length>ReferenceRules.PdfBytes)throw new InvalidDataException();
   using var pdf=PdfDocument.Open(input,new ParsingOptions{UseLenientParsing=false});
   if(pdf.IsEncrypted||pdf.NumberOfPages is <1 or >ReferenceRules.MaxPages)throw new InvalidDataException();
   var result=new ReferencePayload();int chars=0;
   foreach(var page in pdf.GetPages()){
    var text=ContentOrderTextExtractor.GetText(page,true).Normalize(System.Text.NormalizationForm.FormKC);
    text=new string(text.Where(c=>!char.IsControl(c)||c is '\n' or '\r' or '\t').ToArray());
    chars=checked(chars+text.Length);if(chars>ReferenceRules.MaxCharacters)throw new InvalidDataException();
    result.Pages.Add(new(){Number=page.Number,Text=text});
   }
   ReferenceRules.ValidatePayload(result);
   await File.WriteAllTextAsync(output,JsonSerializer.Serialize(result));
  }catch{Environment.ExitCode=21;Console.Error.WriteLine("PDF_TEXT_UNAVAILABLE: encrypted, scanned, unsupported, malformed or over the configured limits.");}
 }
}
public sealed class ReferenceJob {
 public Guid Id {get;}=Guid.NewGuid();public required Guid LabId {get;init;}public required Guid OwnerId {get;init;}public required Guid AssetId {get;init;}public required string Input {get;init;}public required string Output {get;init;}
 public DateTime CreatedAt {get;}=DateTime.UtcNow;public string Status {get;set;}="Queued";public string Error {get;set;}="";
 public object View()=>new{Id,AssetId,Status,Error,CreatedAt};
}
/// <summary>One bounded background extractor, child-process deadline + memory watchdog. Not an antivirus or an OS sandbox.</summary>
public sealed class ReferenceWorker(FileVault vault,ILogger<ReferenceWorker> log):BackgroundService {
 readonly Channel<ReferenceJob> queue=Channel.CreateBounded<ReferenceJob>(new BoundedChannelOptions(4){SingleReader=true,FullMode=BoundedChannelFullMode.Wait});
 readonly ConcurrentDictionary<Guid,ReferenceJob> jobs=new();readonly object sync=new();
 public ReferenceJob Enqueue(Guid lab,Guid owner,MediaAsset asset){lock(sync){
  foreach(var old in jobs.Values.Where(x=>x.CreatedAt<DateTime.UtcNow.AddMinutes(-20)&&x.Status is not("Queued" or "Working")).ToArray()){jobs.TryRemove(old.Id,out _);try{File.Delete(old.Output);}catch{}}
  Rules.Require(jobs.Count<12&&!jobs.Values.Any(x=>x.OwnerId==owner&&x.Status is "Queued" or "Working"),"يوجد تجهيز جارٍ أو امتلأ الطابور؛ انتظر ثم أعد المحاولة.","REFERENCE_BUSY",429);
  var dir=Path.Combine(vault.Root,".reference-work");Directory.CreateDirectory(dir);var job=new ReferenceJob{LabId=lab,OwnerId=owner,AssetId=asset.Id,Input=vault.FilePath(asset),Output=Path.Combine(dir,Guid.NewGuid()+".json")};
  jobs[job.Id]=job;if(!queue.Writer.TryWrite(job)){jobs.TryRemove(job.Id,out _);throw new DomainError("REFERENCE_BUSY","طابور تجهيز PDF ممتلئ؛ أعد المحاولة بعد قليل.",429);}return job;
 }}
 public ReferenceJob Find(Guid id,Guid lab,Guid owner)=>jobs.TryGetValue(id,out var j)&&j.LabId==lab&&j.OwnerId==owner?j:throw new DomainError("NOT_FOUND","جلسة تجهيز غير موجودة أو انتهت؛ الملف المرفوع محفوظ ويمكن تجهيزه مجددًا.",404);
 protected override async Task ExecuteAsync(CancellationToken stop){
  var previewDir=Path.Combine(vault.Root,".reference-work");if(Directory.Exists(previewDir))foreach(var old in Directory.EnumerateFiles(previewDir,"*.json").Take(2000))try{if(File.GetLastWriteTimeUtc(old)<DateTime.UtcNow.AddHours(-24))File.Delete(old);}catch{}
  await foreach(var j in queue.Reader.ReadAllAsync(stop)){
   try{
    using var timeout=CancellationTokenSource.CreateLinkedTokenSource(stop);timeout.CancelAfter(TimeSpan.FromSeconds(90));
    using var heavy=await ResourceBudget.Enter(timeout.Token);j.Status="Working";
    var executable=Environment.ProcessPath??throw new InvalidOperationException();var psi=new ProcessStartInfo(executable){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true};
    if(Path.GetFileNameWithoutExtension(executable).Equals("dotnet",StringComparison.OrdinalIgnoreCase))psi.ArgumentList.Add(typeof(ReferenceWorker).Assembly.Location);
    psi.ArgumentList.Add("--reference-extract");psi.ArgumentList.Add(j.Input);psi.ArgumentList.Add(j.Output);
    // Child needs no connection string, JWT or application keys. Clear configuration secrets and cap its GC heap.
    foreach(var key in psi.Environment.Keys.Where(k=>k.Contains("__")||k.StartsWith("PG",StringComparison.OrdinalIgnoreCase)||k.StartsWith("Bootstrap",StringComparison.OrdinalIgnoreCase)||k.Contains("PASSWORD",StringComparison.OrdinalIgnoreCase)).ToArray())psi.Environment.Remove(key);
    psi.Environment["DOTNET_GCHeapHardLimit"]="0x8000000";psi.Environment["DOTNET_GCServer"]="0";
    using var process=Process.Start(psi)??throw new IOException();using var tracked=ResourceBudget.Track(process);
    var err=process.StandardError.ReadToEndAsync(timeout.Token);var stdout=process.StandardOutput.ReadToEndAsync(timeout.Token);
    var clock=Stopwatch.StartNew();try{while(!process.HasExited){timeout.Token.ThrowIfCancellationRequested();process.Refresh();if(process.WorkingSet64>256L*1024*1024||clock.Elapsed>TimeSpan.FromSeconds(35))throw new IOException("Extraction resource limit.");await Task.Delay(150,timeout.Token);}await process.WaitForExitAsync(timeout.Token);await Task.WhenAll(err,stdout);if(process.ExitCode!=0||!File.Exists(j.Output)||new FileInfo(j.Output).Length>ReferenceRules.PayloadBytes)throw new InvalidDataException();}
    finally{try{if(!process.HasExited)process.Kill(true);}catch{}}
    var payload=JsonSerializer.Deserialize<ReferencePayload>(await File.ReadAllTextAsync(j.Output,timeout.Token))??throw new InvalidDataException();ReferenceRules.ValidatePayload(payload);j.Status="Ready";
   }catch(OperationCanceledException)when(stop.IsCancellationRequested){j.Error="توقف السيرفر أثناء التجهيز؛ أعد التجهيز.";j.Status="Failed";break;}
   catch(Exception ex){j.Error="تعذر استخراج نص آمن ضمن حدود الموارد. قد يكون PDF مصوّرًا أو محميًا أو تالفًا. استخدم ملفًا نصيًا أو الصق النص، ثم راجعه قبل الاعتماد.";j.Status="Failed";try{File.Delete(j.Output);}catch{}log.LogWarning("Reference extraction {JobId} failed ({Type}); contents omitted",j.Id,ex.GetType().Name);}
  }
 }
}
/// <summary>Bounded admission; no unbounded Task.Run, no shared student answer cache.</summary>
public sealed class LocalAssistantGate:IDisposable {
 readonly ConcurrencyLimiter limiter=new(new(){PermitLimit=4,QueueLimit=32,QueueProcessingOrder=QueueProcessingOrder.OldestFirst});
 readonly ConcurrentDictionary<Guid,byte> activeUsers=new();
 public async Task<IDisposable> Enter(Guid user,CancellationToken ct){
  Rules.Require(activeUsers.TryAdd(user,0),"انتظر انتهاء طلبك السابق.","ASSISTANT_REQUEST_PENDING",429);RateLimitLease? lease=null;
  try{if(ResourceBudget.Pressure>.92)throw new DomainError("ASSISTANT_BUSY","المساعد متوقف مؤقتًا لحماية موارد المنصة. أعد المحاولة بعد قليل.",429);lease=await limiter.AcquireAsync(1,ct);if(!lease.IsAcquired)throw new DomainError("ASSISTANT_BUSY","المساعد مشغول الآن؛ أعد المحاولة بعد قليل.",429);return new Release(()=>{lease.Dispose();activeUsers.TryRemove(user,out _);});}
  catch{lease?.Dispose();activeUsers.TryRemove(user,out _);throw;}
 }
 sealed class Release(Action a):IDisposable{bool done;public void Dispose(){if(!done){done=true;a();}}}
 public void Dispose()=>limiter.Dispose();
}
public sealed class LocalReferenceService(FileVault vault):IDisposable {
 readonly MemoryCache cache=new(new MemoryCacheOptions{SizeLimit=16L*1024*1024});
 public static async Task ValidateLinks(Lab lab,Definition d,AppDb db){
  var refs=d.Assistant?.References??[];Rules.Require(refs.Count<=ReferenceRules.MaxReferences,"الحد أربعة مراجع لكل لاب.");
  foreach(var r in refs){
   Rules.Require(r.Purpose is ReferenceRules.Learning or ReferenceRules.Grading,"نوع المرجع غير صالح.");
   Rules.Require(await db.Assets.AnyAsync(a=>a.Id==r.AssetId&&a.LabId==lab.Id&&a.Purpose==r.Purpose&&!a.Deleted),"المرجع غير موجود أو لا يتبع هذا اللاب أو لا يطابق نوعه.","REFERENCE_SCOPE",409);
   if(r.SourcePdfAssetId is Guid pdf)Rules.Require(await db.Assets.AnyAsync(a=>a.Id==pdf&&a.LabId==lab.Id&&a.Purpose==ReferenceRules.Pdf&&!a.Deleted),"PDF الأصلي لا يتبع هذا اللاب.","REFERENCE_SCOPE",409);
  }
  foreach(var section in d.Sections())foreach(var activity in section.Blocks.Select(b=>b.Simulation).Append(section.Simulation).Where(a=>a!=null)){
   Rules.Require(!activity!.ExternalAssistantEnabled||activity.AssistantReference!=null||activity.ExternalAssistantReference!=null,"لا يمكن تفعيل مساعد الذكاء الاصطناعي للمحاكاة دون ملف مرجع مرفق في الحزمة (أرفقه عند الاستيراد أو التصدير من مركز المحاكيات).","REFERENCE_SCOPE",409);
   if(activity.ExternalAssistantReference==null)continue;
   var r=activity!.ExternalAssistantReference!;
   Rules.Require(r.Purpose==ReferenceRules.Learning&&r.Title is {Length:>0 and <=150}&&!string.IsNullOrWhiteSpace(r.Title),"مرجع المحاكاة يجب أن يكون مرجعًا تعليميًا معتمدًا (PDF أو نصًا).","REFERENCE_SCOPE",409);
   var asset=await db.Assets.AsNoTracking().SingleOrDefaultAsync(a=>a.Id==r.AssetId&&a.LabId==lab.Id&&a.Purpose==ReferenceRules.Learning&&!a.Deleted);
   Rules.Require(asset!=null,"مرجع المحاكاة غير موجود أو لا يتبع هذا اللاب.","REFERENCE_SCOPE",409);
   if(r.SourcePdfAssetId is Guid pdfId){
    var pdf=await db.Assets.AsNoTracking().SingleOrDefaultAsync(a=>a.Id==pdfId&&a.LabId==lab.Id&&a.Purpose==ReferenceRules.Pdf&&!a.Deleted);
    Rules.Require(pdf!=null,"ملف PDF الأصلي للمرجع لا يتبع هذا اللاب.","REFERENCE_SCOPE",409);
   }else if(activity.External!=null){
    throw new DomainError("REFERENCE_SCOPE","مرجع المحاكاة الخارجية يجب أن يرتبط بملف PDF أصلي معتمد.",409);
   }
  }
  foreach(var s in d.Sections())foreach(var p in s.Practice.Where(p=>p.Type=="Rubric"&&p.Rubric?.ReferenceAssetId!=null))Rules.Require(refs.Any(r=>r.AssetId==p.Rubric!.ReferenceAssetId&&r.Purpose==ReferenceRules.Grading&&(r.SectionIds.Count==0||r.SectionIds.Contains(s.Id))),"نموذج السؤال يجب أن يرتبط بمرجع تصحيح خاص داخل اللاب نفسه.","RUBRIC_REFERENCE_SCOPE",409);
 }
 public async Task<SearchPassage[]> Read(MediaAsset asset,string title,CancellationToken ct){
  var key=asset.Id+":"+asset.Sha256+":"+title;
  if(cache.TryGetValue<SearchPassage[]>(key,out var existing))return existing!;
  var payload=await Payload(asset,ct);Rules.Require(payload.Purpose==ReferenceRules.Learning,"مرجع التصحيح ليس مصدرًا للتشات.","REFERENCE_PRIVATE",403);
  var index=LocalSearch.Build(title,payload);long estimate=payload.Pages.Sum(x=>(long)x.Text.Length)*20+index.Length*1024;
  cache.Set(key,index,new MemoryCacheEntryOptions{Size=Math.Max(1024,estimate),SlidingExpiration=TimeSpan.FromMinutes(10)});return index;
 }
 public async Task<ReferencePayload> Payload(MediaAsset asset,CancellationToken ct){
  Rules.Require(asset.Bytes<=ReferenceRules.PayloadBytes,"المرجع أكبر من الحد.");
  var path=vault.FilePath(asset);Rules.Require(File.Exists(path)&&new FileInfo(path).Length==asset.Bytes,"ملف المرجع مفقود أو تغير؛ راجع التخزين.","REFERENCE_FILE_MISSING",409);
  var bytes=await File.ReadAllBytesAsync(path,ct);Rules.Require(Convert.ToHexString(SHA256.HashData(bytes)).Equals(asset.Sha256,StringComparison.OrdinalIgnoreCase),"بصمة المرجع لا تطابق النسخة المعتمدة.","REFERENCE_CHECKSUM",409);
  var payload=JsonSerializer.Deserialize<ReferencePayload>(bytes)??throw new InvalidDataException();ReferenceRules.ValidatePayload(payload);Rules.Require(payload.Purpose==asset.Purpose,"نوع محتوى المرجع غير متسق.","REFERENCE_SCOPE",409);return payload;
 }
 public void Dispose()=>cache.Dispose();
}
