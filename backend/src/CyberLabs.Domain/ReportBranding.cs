namespace CyberLabs.Domain;
/// <summary>One platform-wide, validated report logo stored with the database.</summary>
public sealed class ReportBranding {
 public int Id {get;set;}=1;
 public bool Enabled {get;set;}
 public byte[] LogoPng {get;set;}=[];
}
