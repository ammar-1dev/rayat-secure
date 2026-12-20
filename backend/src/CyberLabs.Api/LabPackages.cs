using System.IO.Compression;
using System.Text;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using CyberLabs.Domain;
using CyberLabs.Infrastructure;
using CyberLabs.Backup;
using CyberLabs.Transfer;
using Microsoft.EntityFrameworkCore;
using CyberLabs.Api.Auditing;
namespace CyberLabs.Api;
public record LabAssetPackage(Guid Id,string Name,string Purpose,string Mime,long Bytes,double DurationSeconds,string Sha256);
public record LabLabel(string Kind,string Name,string Description);
public record PortableLab(int Format,string Release,string Name,string Description,string Kind,decimal TotalPoints,int Minutes,Definition Definition,string VerificationKey,List<LabAssetPackage> Assets,List<LabLabel> Labels);
public static class LabPackages {
 public const long Limit=64L*1024*1024*1024;
 public static (int Format,string Release) FormatFor(Definition d)=>ReferenceRules.SimulationReferences(d).Any()?(6,"0.17.0-simref1"):d.Sections().Any(CatalogRules.Shared)?(5,"0.16.0-shared1"):d.Sections().Any(ManagedRules.Flexible)?(4,"0.14.0-managed1"):d.Assistant!=null||d.Sections().Any(s=>s.Practice.Any(p=>p.Type=="Rubric"))?(3,"0.12.0-local1"):d.Sections().Any(s=>s.Type=="Practical"||s.Blocks.Any(b=>b.Kind=="Simulation"))?(2,"0.11.0-sim1"):(1,"0.7.0");
 public static bool Supports(int format,string release,Definition d)=>
  ((format==1&&release=="0.7.0")||(format==2&&release=="0.11.0-sim1")||(format==3&&release=="0.12.0-local1")||(format==4&&release=="0.14.0-managed1")||(format==5&&release=="0.16.0-shared1")||(format==6&&release=="0.17.0-simref1"))&&
  (!d.Sections().Any(CatalogRules.Shared)||format>=5)&&(!ReferenceRules.SimulationReferences(d).Any()||format>=6)&&(!d.Sections().Any(ManagedRules.Flexible)||format>=4)&&(d.Assistant==null&&!d.Sections().Any(s=>s.Practice.Any(p=>p.Type=="Rubric"))||format>=3);

 internal static string BuiltInHash(string file){using var h=SHA256.Create();using var f=File.OpenRead(file);return Convert.ToHexString(h.ComputeHash(f)).ToLowerInvariant();}
 public static List<Guid> Referenced(Definition d)=>d.Sections().SelectMany(s=>s.Blocks.Where(b=>b.AssetId.HasValue).Select(b=>b.AssetId!.Value).Concat(s.TaskVariants.Where(v=>v.AssetId!=Guid.Empty).Select(v=>v.AssetId)).Concat(s.TemplateAssetId.HasValue?[s.TemplateAssetId.Value]:[])).Concat(d.ImageAssets()).Concat(ReferenceRules.Assets(d)).Distinct().ToList();
 public static async Task Export(Guid labId,AppDb db,FileVault vault,IConfiguration cfg,string file,string password,CancellationToken ct){
  using var pin=BackupFileFence.Begin();await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead,ct);var l=await db.Labs.AsNoTracking().SingleAsync(l=>l.Id==labId,ct);Rules.Require(l.VerificationSecret!=null,"هذا لاب قديم بمفتاح المنصة العام. لا نُصدّره بمفتاح شامل؛ أنشئ لابًا جديدًا قابلًا للنقل.","LEGACY_LAB_KEY",409);var d=Json.Read<Definition>(l.Definition);Rules.Require(Rules.Validate(l,d,true).Count==0,"أكمل صحة اللاب وموازنة النقاط قبل التصدير.");var refs=Referenced(d);var assets=await db.Assets.AsNoTracking().Where(a=>refs.Contains(a.Id)&&!a.Deleted&&a.LabId==l.Id).ToListAsync(ct);Rules.Require(assets.Count==refs.Count,"أصل مستخدم مفقود.");Rules.Require(assets.Count<=10000&&assets.Sum(a=>a.Bytes)<=Limit,"حزمة لاب أكبر من الحد.");if(new DriveInfo(Path.GetPathRoot(Path.GetFullPath(file))!).AvailableFreeSpace<checked(3*assets.Sum(a=>a.Bytes)+1024L*1024*1024))throw new IOException("Insufficient export working space.");var labels=await db.CollectionLabs.Where(x=>x.LabId==labId).Join(db.Collections,x=>x.CollectionId,c=>c.Id,(x,c)=>new LabLabel(c.Kind,c.Name,c.Description)).ToListAsync(ct);var version=FormatFor(d);var portable=new PortableLab(version.Format,version.Release,l.Name,l.Description,l.Kind,l.TotalPoints,l.Minutes,d,LabSecrets.Verifier(l,cfg),assets.Select(a=>new LabAssetPackage(a.Id,a.Name,a.Purpose,a.Mime,a.Bytes,a.DurationSeconds,a.Sha256)).ToList(),labels);await tx.CommitAsync(ct);
  var zipPath=file+".payload";try{using(var zip=ZipFile.Open(zipPath,ZipArchiveMode.Create)){
   await using(var meta=zip.CreateEntry("lab.json",CompressionLevel.Fastest).Open())await JsonSerializer.SerializeAsync(meta,portable,cancellationToken:ct);
   foreach(var a in assets){ct.ThrowIfCancellationRequested();var source=vault.FilePath(a);SafePackage.NoLinkedParents(Path.GetDirectoryName(source)!);if((File.GetAttributes(source)&FileAttributes.ReparsePoint)!=0)throw new IOException("Linked asset.");await using var input=File.OpenRead(source);if(input.Length!=a.Bytes)throw new InvalidDataException("Asset size changed.");await using var target=zip.CreateEntry("assets/"+a.Id+".bin",CompressionLevel.NoCompression).Open();using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);var b=new byte[131072];int n;while((n=await input.ReadAsync(b,ct))>0){DiskBudget.Ensure(file);await target.WriteAsync(b.AsMemory(0,n),ct);hash.AppendData(b,0,n);}if(Convert.ToHexString(hash.GetHashAndReset())!=a.Sha256!.ToUpperInvariant())throw new InvalidDataException("Asset checksum changed.");}
  }await BackupCrypto.Encrypt(zipPath,file,password,ct);
   var fp=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(portable.VerificationKey))).ToLowerInvariant();
   AuditLog.Emit(AuditActions.LabKeyFingerprintChecked,new{labId=labId,keyFingerprint=fp,keyNeverLogged=true,portableKey=true},target:labId.ToString(),outcome:AuditOutcomes.Success,severity:AuditSeverities.Info);
   AuditLog.Emit(AuditActions.LabExported,new{labId=labId,release=portable.Release,format=portable.Format,assets=assets.Count,keyFingerprint=fp,archiveSha256=BuiltInHash(file),platformMasterKeyExported=false,secretsNeverLogged=true},target:labId.ToString(),outcome:AuditOutcomes.Success,severity:AuditSeverities.Info);
  }finally{if(File.Exists(zipPath))File.Delete(zipPath);}
 }
 public static Definition Remap(Definition original,Dictionary<Guid,Guid> ids){
  var node=JsonNode.Parse(JsonSerializer.Serialize(original))!;
  // Assets are re-bound from the package map. Prerequisites point at other labs and must
  // stay untouched; invented ids there would silently break learning paths after import.
  void Walk(JsonNode? n){
   if(n is JsonObject obj){foreach(var kv in obj.ToArray()){
    var key=kv.Key.ToLowerInvariant();
    if(key=="prerequisites")continue;
    if(key=="sectionids"&&kv.Value is JsonArray scope){for(int i=0;i<scope.Count;i++){if(Guid.TryParse(scope[i]?.ToString(),out var old)&&ids.TryGetValue(old,out var fresh))scope[i]=fresh.ToString();}continue;}
    if((key is "id" or "assetid" or "coverassetid" or "imageassetid" or "templateassetid" or "sourcepdfassetid" or "referenceassetid")&&kv.Value is JsonValue v&&v.TryGetValue<string>(out var s)&&Guid.TryParse(s,out var id)&&id!=Guid.Empty){
     var assetRef=key is "assetid" or "coverassetid" or "imageassetid" or "templateassetid" or "sourcepdfassetid" or "referenceassetid";
     if(!ids.TryGetValue(id,out var replace)){
      if(assetRef)continue; // keep an unresolvable asset reference so validation reports it
      replace=Guid.NewGuid();ids[id]=replace;
     }
     obj[kv.Key]=replace.ToString();
    }else Walk(kv.Value);
   }}else if(n is JsonArray arr){for(int i=0;i<arr.Count;i++)Walk(arr[i]);}
  }
  Walk(node);
  AuditLog.Emit(AuditActions.LabIdentifiersRemapped,new{mappedIdentifiers=ids.Count,deterministicWithinPackage=true,originalIdsNeverLogged=true},outcome:AuditOutcomes.Success,severity:AuditSeverities.Info);
  return node.Deserialize<Definition>()??throw new InvalidDataException();
 }
 public static async Task<Guid> Import(string archive,string password,Guid owner,AppDb db,FileVault vault,IConfiguration cfg,string work,CancellationToken ct){
  var zipPath=Path.Combine(work,"payload.zip");await BackupCrypto.Decrypt(archive,zipPath,password,ct);using var zip=ZipFile.OpenRead(zipPath);if(zip.Entries.Count>10001)throw new InvalidDataException("Too many lab entries.");var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);foreach(var e in zip.Entries){if(!names.Add(e.FullName)||e.FullName!="lab.json"&&!System.Text.RegularExpressions.Regex.IsMatch(e.FullName,@"^assets/[a-fA-F0-9-]{36}\.bin$")||((e.ExternalAttributes>>16)&0xF000)==0xA000)throw new InvalidDataException("Unsafe lab package entry.");}
  var meta=zip.GetEntry("lab.json")??throw new InvalidDataException("Missing lab descriptor.");if(meta.Length>16*1024*1024)throw new InvalidDataException("Descriptor too large.");using var limited=new MemoryStream();await using(var input=meta.Open()){var b=new byte[65536];int n;while((n=await input.ReadAsync(b,ct))>0){if(limited.Length+n>16*1024*1024)throw new InvalidDataException();limited.Write(b,0,n);}}limited.Position=0;var p=JsonSerializer.Deserialize<PortableLab>(limited)??throw new InvalidDataException();
  Rules.Require(Supports(p.Format,p.Release,p.Definition)&&p.VerificationKey.Length==64&&p.VerificationKey.All(Uri.IsHexDigit)&&p.Assets!=null&&p.Assets.Count<=10000&&p.Labels!=null&&p.Labels.Count<=1000,"صيغة حزمة اللاب غير مدعومة.");Rules.Require(zip.Entries.Count==p.Assets!.Count+1&&p.Assets.Select(a=>a.Id).Distinct().Count()==p.Assets.Count,"فهرس أصول غير متسق.");long total=0;var map=p.Assets.ToDictionary(a=>a.Id,_=>Guid.NewGuid());var lab=new Lab{CreatorId=owner,Name=p.Name,Description=p.Description,Kind=p.Kind,TotalPoints=p.TotalPoints,Minutes=p.Minutes};lab.VerificationSecret=LabSecrets.Protect(p.VerificationKey,"lab:"+lab.Id,cfg);var definition=Remap(p.Definition,map);lab.Definition=Json.Write(definition);Rules.Require(Rules.Validate(lab,definition,true).Count==0,"تعريف اللاب أو موازنة النقاط غير صالح.");Rules.Require(Referenced(p.Definition).Order().SequenceEqual(p.Assets.Select(a=>a.Id).Order()),"أصول غير مرجعية أو ناقصة.");
  // Encrypted operator transfer contains exercise-owned verifiers, never a platform/worker key.
  // Shared runtime identities are NOT portable host authority: only already-approved LOCAL bank IDs may bind.
  foreach(var choice in definition.Sections().Where(CatalogRules.Shared).SelectMany(s=>s.Managed.Choices))
   Rules.Require(await db.EnvironmentExercises.AnyAsync(e=>e.Id==choice.ExerciseId&&e.TemplateId==choice.TemplateId&&e.Active,ct)&&await db.ManagedTemplates.AnyAsync(t=>t.Id==choice.TemplateId&&t.Active&&t.Runtime==CatalogRules.Runtime,ct),"تمارين الحزمة المشتركة غير مرتبطة ببنك محلي معتمد. لم يُستورد اللاب ولم تُسجل مشينات؛ أعد إنشاء البدائل من بنك المنصة المستقبِلة.","CATALOG_RELINK_REQUIRED",409);
  var declared=p.Assets.Sum(a=>a.Bytes);if(declared<0||declared>Limit||new DriveInfo(Path.GetPathRoot(Path.GetFullPath(work))!).AvailableFreeSpace<checked(2*declared+1024L*1024*1024))throw new IOException("Insufficient import working space.");
  var installed=new List<string>();bool committed=false;await using var tx=await db.Database.BeginTransactionAsync(ct);await db.Lock(Guid.Parse("ef8d0036-c6f2-4231-9369-9c5a0c481adc"));Rules.Require((await db.Assets.Where(a=>a.OwnerId==owner&&!a.Deleted).SumAsync(a=>(long?)a.Bytes,ct)??0)+declared<=2L*1024*1024*1024,"ملفات الحزمة تتجاوز حصة الأصول الحالية للحساب (2GiB على القرص، وليست ميزانية RAM).");Rules.Require((await db.Assets.Where(a=>!a.Deleted).SumAsync(a=>(long?)a.Bytes,ct)??0)+declared<=40L*1024*1024*1024,"حصة أصول المنصة الحالية لا تتسع للحزمة.");
  try{db.Labs.Add(lab);await db.SaveChangesAsync(ct);foreach(var a in p.Assets){if(a.Id==Guid.Empty||a.Purpose is not("Image" or "Video" or "TaskZip" or "TaskTemplate" or "ReferencePdf" or "LearningReference" or "GradingReference")||a.Name.Length>250||Path.GetFileName(a.Name)!=a.Name||a.Bytes<0||a.Bytes>256L*1024*1024||!System.Text.RegularExpressions.Regex.IsMatch(a.Sha256??"","^[a-fA-F0-9]{64}$"))throw new InvalidDataException("Invalid asset metadata.");total=checked(total+a.Bytes);if(total>Limit)throw new InvalidDataException("Lab size limit.");var entry=zip.GetEntry("assets/"+a.Id+".bin")??throw new InvalidDataException("Missing asset.");if(entry.Length!=a.Bytes)throw new InvalidDataException("Size mismatch.");var temp=Path.Combine(work,a.Id+".input");await using(var input=entry.Open())await using(var target=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None,131072,true)){using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);long bytes=0;var b=new byte[131072];int n;while((n=await input.ReadAsync(b,ct))>0){bytes+=n;if(bytes>a.Bytes)throw new InvalidDataException();DiskBudget.Ensure(temp);hash.AppendData(b,0,n);await target.WriteAsync(b.AsMemory(0,n),ct);}if(bytes!=a.Bytes||Convert.ToHexString(hash.GetHashAndReset())!=a.Sha256!.ToUpperInvariant())throw new InvalidDataException("Asset checksum mismatch.");}
    var checkedAsset=await vault.Inspect(temp,a.Purpose,Path.GetExtension(a.Name).ToLowerInvariant(),ct,true);var asset=new MediaAsset{Id=map[a.Id],OwnerId=owner,LabId=lab.Id,Name=checkedAsset.mime=="image/webp"?Path.ChangeExtension(a.Name,".webp"):a.Name,Purpose=a.Purpose,Mime=checkedAsset.mime,Bytes=checkedAsset.bytes,DurationSeconds=checkedAsset.duration,Sha256=checkedAsset.sha,ValidatedAt=DateTime.UtcNow,ScanEngine="FormatValidationOnly",StorageKey=map[a.Id]+".bin"};Directory.CreateDirectory(vault.Root);var dest=vault.FilePath(asset);File.Move(temp,dest,false);installed.Add(dest);db.Assets.Add(asset);}
   await db.SaveChangesAsync(ct);await ContentAuthoring.Prepare(lab,definition,db,cfg);lab.Definition=Json.Write(definition);Rules.Require(Rules.Validate(lab,definition,true).Count==0,"فشل التحقق بعد استيراد الأصول.");
   // Match existing catalog labels only. Never create accounts/library entries or silently publish new taxonomy.
   var unmatched=new List<LabLabel>();foreach(var label in p.Labels!.Distinct()){var match=await db.Collections.FirstOrDefaultAsync(c=>c.Kind==label.Kind&&c.Name==label.Name,ct);if(match==null)unmatched.Add(label);if(match!=null&&!await db.CollectionLabs.AnyAsync(x=>x.LabId==lab.Id&&x.CollectionId==match.Id,ct))db.CollectionLabs.Add(new(){LabId=lab.Id,CollectionId=match.Id});}
   db.Log(owner,"LabImportedDraft",lab.Id,Json.Write(new{mode="Draft",sourceRelease=p.Release,unmatchedLabels=unmatched,noAccountsOrResultsImported=true}));AuditLog.Emit(AuditActions.LabImportedDraft,new{labId=lab.Id,mode="Draft",sourceRelease=p.Release,remappedIds=true,mappedIdentifiers=map.Count,keyFingerprint=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(p.VerificationKey))).ToLowerInvariant(),keyNeverLogged=true,noAccountsOrResults=true,platformMasterKeyExported=false},target:lab.Id.ToString(),outcome:AuditOutcomes.Success,severity:AuditSeverities.Info);await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);committed=true;return lab.Id;
  }finally{if(!committed)foreach(var file in installed)if(File.Exists(file))BackupFileFence.Delete(file);}
 }
}
