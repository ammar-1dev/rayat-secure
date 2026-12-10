using CyberLabs.Domain;
using CyberLabs.Api;
namespace CyberLabs.Tests;
public class CourseworkTests {
 const string Student="عبد الله محمد أحمد خالد";
 [Theory][InlineData(".zip")][InlineData(".rar")][InlineData(".7z")][InlineData(".tar")][InlineData(".tar.gz")][InlineData(".tgz")]
 public void SupportedArchivesMatchCompoundRegisteredName(string ext)=>Assert.Equal(Student+ext,CourseworkRules.CheckFile(Student,Student+ext,CourseworkRules.MaxBytes));
 [Theory][InlineData("student.zip")][InlineData("../عبد الله محمد أحمد خالد.zip")][InlineData("عبد الله محمد أحمد خالد/evil.zip")][InlineData("عبد الله محمد أحمد خالد.zip.exe")][InlineData("عبد الله محمد أحمد خالد:other.zip")][InlineData("عبد الله محمد أحمد خالد.zip\n")]
 public void WrongNameTraversalOrExtensionRejected(string n)=>Assert.Throws<DomainError>(()=>CourseworkRules.CheckFile(Student,n,40));
 [Fact] public void CanonicalWhitespaceAndFormatMarksProduceSafeName()=>Assert.Equal(Student+".zip",CourseworkRules.CheckFile("\u200fعبد  الله محمد أحمد خالد ","عبد الله  محمد أحمد خالد.ZIP",50));
 [Theory][InlineData(0)][InlineData(-1)][InlineData(250000001)][InlineData(long.MaxValue)]
 public void InvalidSizesRejected(long bytes)=>Assert.Throws<DomainError>(()=>CourseworkRules.CheckFile(Student,Student+".zip",bytes));
 [Theory][InlineData("CON")][InlineData("nul")][InlineData("COM1")][InlineData("../name")][InlineData("a:b")]
 public void UnsafeRegisteredNameRequiresCorrection(string n)=>Assert.Throws<DomainError>(()=>CourseworkRules.CheckFile(n,n+".zip",40));
 [Theory][InlineData("1234567890",true)][InlineData("0000000000",true)][InlineData("123",false)][InlineData("١٢٣٤٥٦٧٨٩٠",false)][InlineData("1234567890\n",false)][InlineData("+123456789",false)]
 public void CodeIsExactlyTenAsciiDigits(string s,bool valid)=>Assert.Equal(valid,CourseworkRules.ValidCode(s));
 [Fact] public void OpeningInclusiveClosingExclusive(){var now=DateTime.UtcNow;var a=new Coursework{Status="Published",OpensAt=now,ClosesAt=now.AddHours(1)};Assert.True(CourseworkRules.IsOpen(a,now));Assert.False(CourseworkRules.IsOpen(a,now.AddTicks(-1)));Assert.True(CourseworkRules.IsOpen(a,a.ClosesAt.AddTicks(-1)));Assert.False(CourseworkRules.IsOpen(a,a.ClosesAt));a.Status="Draft";Assert.False(CourseworkRules.IsOpen(a,now));}
 [Theory][InlineData("=SUM(A1)")][InlineData("+123")][InlineData("-123")][InlineData("@evil")][InlineData("\tformula")]
 public void CsvNeutralizesSpreadsheetFormulas(string s)=>Assert.StartsWith("\"'",CourseworkRules.Csv(s));
 [Fact] public void CsvQuotesCommasAndQuotes()=>Assert.Equal("\"a,\"\"b\"",CourseworkRules.Csv("a,\"b"));
 [Fact] public void FolderSegmentsNeverTraverse(){Assert.DoesNotContain('/',CourseworkRules.SafeSegment("../../sample"));Assert.DoesNotContain('\\',CourseworkRules.SafeSegment("a\\b"));Assert.Equal("student",CourseworkRules.SafeSegment("..."));Assert.Equal(60,CourseworkRules.SafeSegment(new string('a',200)).Length);}
 [Fact] public void ArchiveSignatureIsCheckedWithoutExtraction(){LibraryEndpoints.ValidateSignature(Student+".zip",new byte[]{80,75,5,6});Assert.Throws<DomainError>(()=>LibraryEndpoints.ValidateSignature(Student+".zip",new byte[]{1,2,3,4}));}
 [Fact] public void DraftValidationChecksRequiredFieldsAndTime(){var a=new Coursework{Subject="مادة",Title="تقرير",Level="مستوى أول",Instructions="أعد التقرير",OpensAt=DateTime.UtcNow,ClosesAt=DateTime.UtcNow.AddDays(1)};CourseworkRules.Validate(a);a.ClosesAt=a.OpensAt;Assert.Throws<DomainError>(()=>CourseworkRules.Validate(a));a.ClosesAt=DateTime.UtcNow.AddDays(1);a.Instructions="";Assert.Throws<DomainError>(()=>CourseworkRules.Validate(a));}
}
