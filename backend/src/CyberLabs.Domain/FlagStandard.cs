namespace CyberLabs.Domain;

/// <summary>Rules for newly generated flags. Legacy verifiers must not be rewritten.</summary>
public static class FlagStandard {
 public const string DefaultPrefix = "rayat";
 public static bool IsValidPrefix(string value) => value.Length is >= 1 and <= 32 && value.All(c => char.IsAsciiLetterOrDigit(c) || c == '_');
 public static string PrefixOrDefault(string? value) {
  if (string.IsNullOrWhiteSpace(value)) return DefaultPrefix;
  var prefix = value.Trim();
  if (!IsValidPrefix(prefix)) throw new ArgumentException("Invalid flag prefix.", nameof(value));
  return prefix;
 }
 public static bool IsValidContent(string? content) => !string.IsNullOrWhiteSpace(content) && content.Length <= 400 && !content.Any(c => char.IsControl(c) || c is '{' or '}');
 public static bool TryExtract(string flag,string? prefix,out string content) {
  content="";if(prefix==null)return false;var text=flag.Trim();var start=prefix+"{";if(!text.StartsWith(start,StringComparison.Ordinal)||!text.EndsWith('}'))return false;content=text[start.Length..^1];return IsValidContent(content);
 }
 public static string Compose(string? prefix, string content) {
  if (!IsValidContent(content))
   throw new ArgumentException("Invalid flag content.", nameof(content));
  return PrefixOrDefault(prefix) + "{" + content + "}";
 }
}
