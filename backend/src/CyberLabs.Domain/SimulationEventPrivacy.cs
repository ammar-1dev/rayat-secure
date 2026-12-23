namespace CyberLabs.Domain;

/// <summary>
/// Avoid copying platform-generated session flags into the separate event archive.
/// This does not detect arbitrary credentials typed by a user and does not sanitize
/// session state, files, snapshots, earlier events, or values from other sessions.
/// </summary>
public static class SimulationEventPrivacy {
 public const string Hidden="[محجوب]";
 public static string RedactKnownFlags(string text,SimState state){
  var flags=state.Flags.Values.Append(state.Flag).Append(state.RewardFlag)
   .Where(s=>!string.IsNullOrEmpty(s)).Distinct(StringComparer.Ordinal)
   .OrderByDescending(s=>s.Length);
  foreach(var flag in flags)text=text.Replace(flag,Hidden,StringComparison.Ordinal);
  return text;
 }
 public static string Input(string kind,string input,string flag,IReadOnlyDictionary<string,string>? fields,SimState state){
  if(kind=="Submit")return string.IsNullOrWhiteSpace(flag)?"":Hidden;
  if(kind is "Fields" or "Verify"&&fields!=null)return Json.Write(fields.ToDictionary(x=>x.Key,x=>RedactKnownFlags(x.Value,state),StringComparer.Ordinal));
  return RedactKnownFlags(input,state);
 }
}
