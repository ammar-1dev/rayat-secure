using System.Text;
namespace CyberLabs.Domain;
// Intentionally public metadata: only prefix, punctuation and answer length are disclosed.
public static class FlagHints {
 public static string Create(string raw){
  var text=raw.Trim();var start=text.IndexOf('{');var prefix="flag";var payload=text;
  if(start>0&&text.EndsWith('}')&&text[..start].Length<=32&&text[..start].All(c=>char.IsAsciiLetterOrDigit(c)||c is '_' or '-')){prefix=text[..start];payload=text[(start+1)..^1];}
  var masked=new StringBuilder();foreach(var rune in payload.EnumerateRunes())masked.Append(rune.IsAscii&&!Rune.IsLetterOrDigit(rune)&&!Rune.IsControl(rune)&&rune.Value is not (123 or 125)?rune.ToString():"*");
  return prefix+"{"+masked+"}";
 }
 public static string WithPrefix(string? hint,string? prefix){if(string.IsNullOrEmpty(hint)||string.IsNullOrEmpty(prefix))return hint??"";var open=hint.IndexOf('{');return open<0?hint:prefix+hint[open..];}
 public static bool Valid(string? hint){if(string.IsNullOrEmpty(hint))return true;if(hint.Length>560)return false;var open=hint.IndexOf('{');return open>0&&open<=32&&hint.EndsWith('}')&&hint[..open].All(c=>char.IsAsciiLetterOrDigit(c)||c is '_' or '-')&&hint[(open+1)..^1].All(c=>char.IsAscii(c)&&!char.IsLetterOrDigit(c)&&!char.IsControl(c)&&c is not ('{' or '}'));}
}
