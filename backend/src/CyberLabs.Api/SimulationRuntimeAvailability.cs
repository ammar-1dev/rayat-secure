using CyberLabs.Domain;
namespace CyberLabs.Api;

/// <summary>Prevent exposing a published lab or starting a room with an unavailable student simulation.</summary>
public static class SimulationRuntimeAvailability {
 // Production must not execute untrusted student designs before isolation is verified.
 public static void EnforceProductionLock(ConfigurationManager configuration,bool production){
  if(production)configuration.AddInMemoryCollection(new Dictionary<string,string?>{{"Simulation:ExternalStudentRuntime","false"}});
 }
 public static bool ContainsExternal(Definition d)=>d.Sections().Any(s=>
  s.Type=="Practical"&&s.Simulation?.External!=null||
  s.Type=="Explanation"&&s.Blocks.Any(b=>b.Kind=="Simulation"&&b.Simulation?.External!=null));
 public static void RequireAvailable(Definition d,IConfiguration configuration){
  if(ContainsExternal(d))Rules.Require(configuration.GetValue<bool>("Simulation:ExternalStudentRuntime"),"لا يمكن إتاحة لاب يحتوي محاكاة خارجية قبل اكتمال تشغيل الطلاب الآمن.","EXTERNAL_SIMULATION_NOT_READY",409);
 }
}
