using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace CyberLabs.Domain;

// Format 2 is separate from the existing format 1. This parser does not execute or
// render the supplied document. It is NOT an HTML sanitizer or a browser sandbox.
public sealed class ExternalSimulationPackage {
 public int Format { get; set; }
 public string Type { get; set; } = "";
 public string Key { get; set; } = "";
 public string Version { get; set; } = "";
 public string Name { get; set; } = "";
 public string Html { get; set; } = "";
 public List<ExternalSimulationField> Fields { get; set; } = [];
 public List<ExternalSimulationRule> Rules { get; set; } = [];
}
public sealed class ExternalSimulationField {
 public string Id { get; set; } = "";
 public string Kind { get; set; } = "";
 public string Initial { get; set; } = "";
 public int MaxLength { get; set; }
}
public sealed class ExternalSimulationRule {
 public string Id { get; set; } = "";
 public string Title { get; set; } = "";
 public string Field { get; set; } = "";
 public string Kind { get; set; } = "";
 // Private: must never be included in a student-facing response or iframe.
 public string Expected { get; set; } = "";
 public decimal MinimumPercent { get; set; }
}
public record ExternalSimulationPublicField(string Id,string Kind,string Initial,int MaxLength);
public record ExternalSimulationPublicGoal(string Id,string Title);
public record ExternalSimulationPublicDocument(int Format,string Type,string Key,string Version,string Name,string Html,IReadOnlyList<ExternalSimulationPublicField> Fields,IReadOnlyList<ExternalSimulationPublicGoal> Goals);

public static class ExternalSimulationPackageReader {
 public const int MaxPayloadCharacters=512*1024;
 // Levenshtein is quadratic; cap the combined worst-case cells per grading call.
 public const long MaxSimilarityCells=16_000_000;
 static readonly JsonSerializerOptions Options=new(JsonSerializerDefaults.Web){RespectNullableAnnotations=true,UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow,MaxDepth=12};
 static bool Text(string? value,int max,int min=0)=>value!=null&&value.Length>=min&&value.Length<=max&&!value.Contains('\0');
 static bool Key(string? value)=>value!=null&&Regex.IsMatch(value,"^[a-z][a-z0-9_-]{0,63}$",RegexOptions.CultureInvariant|RegexOptions.NonBacktracking);
 static void Require([DoesNotReturnIf(false)] bool condition){if(!condition)throw new FormatException("Invalid external simulation package.");}
 static void UniqueProperties(JsonElement element){
  if(element.ValueKind==JsonValueKind.Object){var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);foreach(var property in element.EnumerateObject()){Require(seen.Add(property.Name));UniqueProperties(property.Value);}}
  else if(element.ValueKind==JsonValueKind.Array)foreach(var child in element.EnumerateArray())UniqueProperties(child);
 }
 public static ExternalSimulationPackage Read(string payload){
  if(payload==null||payload.Length>MaxPayloadCharacters)throw new FormatException("Invalid external simulation package size.");
  try{
   using var document=JsonDocument.Parse(payload,new JsonDocumentOptions{MaxDepth=12});
   Require(document.RootElement.ValueKind==JsonValueKind.Object);UniqueProperties(document.RootElement);
   var p=document.RootElement.Deserialize<ExternalSimulationPackage>(Options);Require(p!=null);Validate(p!);return p!;
  }catch(JsonException e){throw new FormatException("Invalid external simulation package JSON.",e);}
 }
 public static void Validate(ExternalSimulationPackage p){
  Require(p.Format==2&&p.Type=="RayatSecure-ExternalSimulation"&&Key(p.Key)&&Text(p.Version,32,1)&&Text(p.Name,120,2)&&Text(p.Html,200000,1));
  Require(p.Fields!=null&&p.Rules!=null);
  Require(p.Fields.Count is >0 and <=50&&p.Rules.Count is >0 and <=30);
  Require(p.Fields.All(f=>f!=null&&Key(f.Id)&&f.Kind is "text" or "code"&&f.MaxLength is >0 and <=4000&&Text(f.Initial,f.MaxLength)));
  Require(p.Fields.Select(f=>f.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count()==p.Fields.Count);
  Require(p.Rules.All(r=>r!=null&&Key(r.Id)&&Text(r.Title,200,1)&&Key(r.Field)&&p.Fields.Any(f=>f.Id==r.Field)&&r.Kind is "equals" or "contains" or "similarity"&&Text(r.Expected,4000,1)&&r.MinimumPercent is >=0 and <=100));
  Require(p.Rules.Select(r=>r.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count()==p.Rules.Count);
  var cells=p.Rules.Where(r=>r.Kind=="similarity").Sum(r=>(long)r.Expected.Length*p.Fields.Single(f=>f.Id==r.Field).MaxLength);
  Require(cells<=MaxSimilarityCells);
 }
 // Construct a fresh allowlisted student projection; do not serialize the private package.
 public static ExternalSimulationPublicDocument Public(ExternalSimulationPackage p){
  Validate(p);
  return new(p.Format,p.Type,p.Key,p.Version,p.Name,p.Html,p.Fields.Select(f=>new ExternalSimulationPublicField(f.Id,f.Kind,f.Initial,f.MaxLength)).ToArray(),p.Rules.Select(r=>new ExternalSimulationPublicGoal(r.Id,r.Title)).ToArray());
 }
}
