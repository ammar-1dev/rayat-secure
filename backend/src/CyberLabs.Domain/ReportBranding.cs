namespace CyberLabs.Domain;
/// <summary>One platform-wide, validated report logo stored with the database.</summary>
public sealed class ReportBranding {
 public int Id {get;set;}=1;
 public string FlagPrefix {get;set;}="rayat";
 public string Institution {get;set;}="";
 public bool Enabled {get;set;}
 public byte[] LogoPng {get;set;}=[];
}
