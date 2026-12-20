using System.Text.Json;
namespace CyberLabs.Domain;
/// <summary>Never delete a library file used by its saved profile. Invalid profiles fail closed.</summary>
public static class SimulationLibraryAssetPolicy {
 public static bool CanDelete(string? savedProfile,Guid assetId){
  if(savedProfile==null)return true;
  try{
   var p=Json.Read<SimulationLibraryProfile>(savedProfile);
   if(p==null||SimulationLibraryProfileRules.Validate(p).Count!=0)return false;
   return p.Reference==null||(p.Reference.AssetId!=assetId&&p.Reference.SourcePdfAssetId!=assetId);
  }catch(Exception e)when(e is JsonException or NotSupportedException or ArgumentException){return false;}
 }
}
