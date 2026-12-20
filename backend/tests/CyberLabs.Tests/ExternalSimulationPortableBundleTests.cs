using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CyberLabs.Domain;
namespace CyberLabs.Tests;
public class ExternalSimulationPortableBundleTests {
 static ExternalSimulationPackage Doc()=>new(){Format=2,Type="RayatSecure-ExternalSimulation",Key="demo",Name="مثال",Version="1",Html="<main>test</main>",Fields=[new(){Id="answer",Kind="text",MaxLength=100}],Rules=[new(){Id="rule",Title="هدف",Field="answer",Kind="equals",Expected="secret"}]};
 static ExternalSimulationPortableContent Bundle(bool reference=true){var pdf=Encoding.UTF8.GetBytes("%PDF-fake-for-validation-test");var payload=new ReferencePayload{Purpose=ReferenceRules.Learning,SourceName="guide.pdf",SourceSha256=Convert.ToHexString(SHA256.HashData(pdf)),Pages=[new(){Number=1,Text="مرجع"}]};return new(Doc(),new(){Name="مثال",Usage="Assessment",Description="وصف",PdfName=reference?"guide.pdf":null,ReferenceTitle=reference?"المرجع":null},reference?pdf:null,reference?JsonSerializer.SerializeToUtf8Bytes(payload):null);}
 [Theory][InlineData(true)][InlineData(false)] public void RoundTripPreservesContentAndMode(bool reference){var before=Bundle(reference);var after=ExternalSimulationPortableBundle.Read(ExternalSimulationPortableBundle.Write(before));Assert.Equal(before.Profile.Usage,after.Profile.Usage);Assert.Equal(before.Document.Rules[0].Expected,after.Document.Rules[0].Expected);Assert.Equal(before.Pdf,after.Pdf);Assert.Equal(before.Reviewed,after.Reviewed);}
 [Fact] public void RejectsMismatchedPdfHash(){var b=Bundle();b.Pdf![6]^=1;Assert.Throws<FormatException>(()=>ExternalSimulationPortableBundle.Write(b));}
 [Fact] public void RejectsReferenceWithoutPdfAndTraversalFilename(){var b=Bundle() with {Pdf=null};Assert.Throws<FormatException>(()=>ExternalSimulationPortableBundle.Write(b));b=Bundle();b.Profile.PdfName="../guide.pdf";Assert.Throws<FormatException>(()=>ExternalSimulationPortableBundle.Write(b));}
 [Fact] public void RejectsExtraOrDuplicateEntries(){var bytes=ExternalSimulationPortableBundle.Write(Bundle());using var ms=new MemoryStream();ms.Write(bytes);using(var z=new ZipArchive(ms,ZipArchiveMode.Update,true)){using var stream=z.CreateEntry("../outside").Open();stream.WriteByte(1);}Assert.Throws<FormatException>(()=>ExternalSimulationPortableBundle.Read(ms.ToArray()));}
 [Fact] public void RejectsCorruptAndOversizedArchives(){Assert.Throws<FormatException>(()=>ExternalSimulationPortableBundle.Read(new byte[]{1,2,3}));Assert.Throws<FormatException>(()=>ExternalSimulationPortableBundle.Read(new byte[ExternalSimulationPortableBundle.MaxArchiveBytes+1]));}
}
