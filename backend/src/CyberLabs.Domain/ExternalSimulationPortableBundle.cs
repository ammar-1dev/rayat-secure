using System.IO.Compression;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CyberLabs.Domain;

/// <summary>Bounded, unencrypted author-transfer archive; never an HTML sanitizer.</summary>
public sealed class ExternalSimulationPortableProfile {
 public int Format {get;set;}=3;
 public string Type {get;set;}="RayatSecure-ExternalSimulationBundle";
 public string Name {get;set;}="";
 public string Description {get;set;}="";
 public string Usage {get;set;}="Training";
 public string? PdfName {get;set;}
 public string? ReferenceTitle {get;set;}
}
public sealed record ExternalSimulationPortableContent(ExternalSimulationPackage Document,ExternalSimulationPortableProfile Profile,byte[]? Pdf,byte[]? Reviewed);
public static class ExternalSimulationPortableBundle {
 public const int MaxArchiveBytes=13*1024*1024;
 const int MaxManifestBytes=16*1024,MaxDocumentBytes=1024*1024;
 static readonly UTF8Encoding Utf8=new(false,true);
 static readonly JsonSerializerOptions Strict=new(JsonSerializerDefaults.Web){MaxDepth=16,UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow,RespectNullableAnnotations=true};
 static void Require(bool condition){if(!condition)throw new FormatException("Invalid simulation bundle.");}
 static void NoDuplicateProperties(JsonElement e){
  if(e.ValueKind==JsonValueKind.Object){var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);foreach(var p in e.EnumerateObject()){Require(seen.Add(p.Name));NoDuplicateProperties(p.Value);}}
  else if(e.ValueKind==JsonValueKind.Array)foreach(var v in e.EnumerateArray())NoDuplicateProperties(v);
 }
 static T Parse<T>(byte[] bytes){using var doc=JsonDocument.Parse(bytes,new JsonDocumentOptions{MaxDepth=16});NoDuplicateProperties(doc.RootElement);return doc.RootElement.Deserialize<T>(Strict)??throw new FormatException("Invalid bundle metadata.");}
 static void Validate(ExternalSimulationPortableContent c){
  Require(c.Document!=null&&c.Profile!=null);
  ExternalSimulationPackageReader.Read(Json.Write(c.Document));var p=c.Profile!;
  Require(p.Format==3&&p.Type=="RayatSecure-ExternalSimulationBundle");
  Require(SimulationLibraryProfileRules.Validate(new(){Name=p.Name,Description=p.Description,Usage=p.Usage}).Count==0);
  Require((c.Pdf==null)==(c.Reviewed==null));
  if(c.Pdf==null){Require(p.PdfName==null&&p.ReferenceTitle==null);return;}
  Require(c.Pdf.Length>5&&c.Pdf.Length<=ReferenceRules.PdfBytes&&c.Pdf.AsSpan(0,5).SequenceEqual("%PDF-"u8));
  Require(c.Reviewed!.Length>0&&c.Reviewed.Length<=ReferenceRules.PayloadBytes);
  Require(p.PdfName is {Length:>0 and <=160}&&!p.PdfName.Any(char.IsControl)&&p.PdfName==Path.GetFileName(p.PdfName)&&!p.PdfName.Contains('\\')&&p.PdfName.EndsWith(".pdf",StringComparison.OrdinalIgnoreCase));
  Require(p.ReferenceTitle is {Length:>0 and <=150}&&!string.IsNullOrWhiteSpace(p.ReferenceTitle)&&!p.ReferenceTitle.Any(char.IsControl));
  var payload=Parse<ReferencePayload>(c.Reviewed!);ReferenceRules.ValidatePayload(payload);
  Require(payload.Purpose==ReferenceRules.Learning&&payload.SourceSha256.Equals(Convert.ToHexString(SHA256.HashData(c.Pdf)),StringComparison.OrdinalIgnoreCase));
 }
 static byte[] ReadEntry(ZipArchiveEntry entry,int max){
  Require(entry.Length>0&&entry.Length<=max);
  using var input=entry.Open();using var output=new MemoryStream((int)entry.Length);var buffer=new byte[81920];int n,total=0;
  while((n=input.Read(buffer,0,buffer.Length))>0){total=checked(total+n);Require(total<=max&&total<=entry.Length);output.Write(buffer,0,n);}
  Require(total==entry.Length);return output.ToArray();
 }
 public static ExternalSimulationPortableContent Read(byte[] archive){
  try{
   Require(archive is {Length:>=22 and <=MaxArchiveBytes});
   // Reject ZIP64, archive comments, extra trailing content and oversized central
   // directories before ZipArchive materializes a potentially huge entry list.
   var end=archive.AsSpan(archive.Length-22);Require(end[..4].SequenceEqual("PK\x05\x06"u8));
   Require(BinaryPrimitives.ReadUInt16LittleEndian(end[4..])==0&&BinaryPrimitives.ReadUInt16LittleEndian(end[6..])==0&&BinaryPrimitives.ReadUInt16LittleEndian(end[20..])==0);
   var count=BinaryPrimitives.ReadUInt16LittleEndian(end[10..]);Require(count is 2 or 4&&BinaryPrimitives.ReadUInt16LittleEndian(end[8..])==count);
   var directorySize=BinaryPrimitives.ReadUInt32LittleEndian(end[12..]);Require(directorySize<=4096);
   Require((long)directorySize+BinaryPrimitives.ReadUInt32LittleEndian(end[16..])==archive.Length-22);
   using var input=new MemoryStream(archive,false);using var zip=new ZipArchive(input,ZipArchiveMode.Read);
   Require(zip.Entries.Count is 2 or 4);var names=zip.Entries.Select(e=>e.FullName).ToHashSet(StringComparer.Ordinal);
   Require(names.Count==zip.Entries.Count&&names.Contains("profile.json")&&names.Contains("simulation.json"));
   Require(names.All(n=>n is "profile.json" or "simulation.json" or "reference.json" or "reference.pdf"));
   Require((names.Contains("reference.json")&&names.Contains("reference.pdf"))||zip.Entries.Count==2);
   var profile=Parse<ExternalSimulationPortableProfile>(ReadEntry(zip.GetEntry("profile.json")!,MaxManifestBytes));
   var document=ExternalSimulationPackageReader.Read(Utf8.GetString(ReadEntry(zip.GetEntry("simulation.json")!,MaxDocumentBytes)));
   var result=new ExternalSimulationPortableContent(document,profile,names.Contains("reference.pdf")?ReadEntry(zip.GetEntry("reference.pdf")!,(int)ReferenceRules.PdfBytes):null,names.Contains("reference.json")?ReadEntry(zip.GetEntry("reference.json")!,(int)ReferenceRules.PayloadBytes):null);
   Validate(result);return result;
  }catch(Exception e)when(e is IOException or JsonException or DecoderFallbackException or DomainError or ArgumentException or NullReferenceException or OverflowException or NotSupportedException){throw new FormatException("Invalid simulation bundle.",e);}
 }
 public static byte[] Write(ExternalSimulationPortableContent content){
  try{
   Validate(content);using var output=new MemoryStream();using(var zip=new ZipArchive(output,ZipArchiveMode.Create,true)){
    void Add(string name,byte[] bytes){var e=zip.CreateEntry(name,CompressionLevel.Optimal);using var s=e.Open();s.Write(bytes);}
    Add("profile.json",JsonSerializer.SerializeToUtf8Bytes(content.Profile,Strict));Add("simulation.json",Utf8.GetBytes(Json.Write(content.Document)));
    if(content.Pdf!=null){Add("reference.pdf",content.Pdf);Add("reference.json",content.Reviewed!);}
   }
   Require(output.Length<=MaxArchiveBytes);return output.ToArray();
  }catch(Exception e)when(e is JsonException or DomainError or ArgumentException or NullReferenceException or NotSupportedException){throw new FormatException("Invalid simulation bundle.",e);}
 }
}
