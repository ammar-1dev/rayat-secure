namespace CyberLabs.Domain;

// Storage-agnostic snapshot operations. Callers must authorize the session, serialize
// within a transaction, check timing/attempt policy, and persist the result atomically.
public sealed record ExternalSimulationState(int Revision,Guid? LastRequestId,Dictionary<string,string> Values);
public static class ExternalSimulationStateMachine {
 public static ExternalSimulationState Create(ExternalSimulationPackage package){
  ExternalSimulationPackageReader.Validate(package);
  return new(0,null,package.Fields.ToDictionary(f=>f.Id,f=>f.Initial,StringComparer.Ordinal));
 }
 public static ExternalSimulationState Save(ExternalSimulationPackage package,ExternalSimulationState state,int expectedRevision,Guid requestId,IReadOnlyDictionary<string,string> changes){
  ExternalSimulationPackageReader.Validate(package);
  ArgumentNullException.ThrowIfNull(state);ArgumentNullException.ThrowIfNull(changes);
  if(requestId==Guid.Empty)throw new ArgumentException("Request id is required.",nameof(requestId));
  if(state.Revision<0||state.Values==null||state.Values.Count!=package.Fields.Count||package.Fields.Any(f=>!state.Values.TryGetValue(f.Id,out var v)||v==null||v.Length>f.MaxLength||v.Contains('\0')))throw new FormatException("Invalid saved simulation state.");
  // An immediately repeated request is a retry of the previous successful write,
  // not permission to apply different data under the same request id.
  if(state.LastRequestId==requestId)return new(state.Revision,state.LastRequestId,new(state.Values,StringComparer.Ordinal));
  if(expectedRevision!=state.Revision)throw new InvalidOperationException("Simulation state revision conflict.");
  if(changes.Count==0||changes.Count>package.Fields.Count)throw new FormatException("Invalid simulation field changes.");
  var next=new Dictionary<string,string>(state.Values,StringComparer.Ordinal);
  foreach(var (key,value) in changes){
   var field=package.Fields.SingleOrDefault(f=>f.Id==key);
   if(field==null||value==null||value.Length>field.MaxLength||value.Contains('\0'))throw new FormatException("Invalid simulation field change.");
   next[key]=value;
  }
  return new(checked(state.Revision+1),requestId,next);
 }
}
