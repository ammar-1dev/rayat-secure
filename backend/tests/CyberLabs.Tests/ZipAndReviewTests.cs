using System.IO.Compression;
using System.Text.Json;
using CyberLabs.Api;
using CyberLabs.Domain;
namespace CyberLabs.Tests;
public class ZipAndReviewTests {
 static string Archive(params string[] names){var path=Path.GetTempFileName();File.Delete(path);using(var z=ZipFile.Open(path,ZipArchiveMode.Create)){foreach(var name in names){using var w=new StreamWriter(z.CreateEntry(name).Open());w.Write("educational artifact");}}return path;}
 [Fact] public void Zip_format_accepts_normal_archive_without_extracting(){var p=Archive("case/readme.txt","case/data.bin");try{ZipTasks.ValidateArchive(p);Assert.True(File.Exists(p));}finally{File.Delete(p);}}
 [Theory][InlineData("../outside.txt")][InlineData("/absolute.txt")][InlineData("C:/outside.txt")][InlineData("dir/../../outside.txt")][InlineData("dir\\..\\outside.txt")]
 public void Zip_rejects_unsafe_paths(string name){var p=Archive(name);try{Assert.Throws<DomainError>(()=>ZipTasks.ValidateArchive(p));}finally{File.Delete(p);}}
 [Fact] public void Zip_rejects_text_disguised_as_zip(){var p=Path.GetTempFileName();try{File.WriteAllText(p,new string('x',100));Assert.Throws<DomainError>(()=>ZipTasks.ValidateArchive(p));}finally{File.Delete(p);}}
 [Fact] public void Zip_rejects_empty_archive(){var p=Archive();try{Assert.Throws<DomainError>(()=>ZipTasks.ValidateArchive(p));}finally{File.Delete(p);}}
 [Fact] public void Zip_rejects_truncated_archive(){var p=Archive("file.txt");try{var b=File.ReadAllBytes(p);File.WriteAllBytes(p,b[..^10]);Assert.Throws<DomainError>(()=>ZipTasks.ValidateArchive(p));}finally{File.Delete(p);}}
 [Theory][InlineData(".txt")][InlineData(".rar")][InlineData(".7z")][InlineData(".exe")]
 public void TaskZip_only_accepts_zip_extension(string ext)=>Assert.Throws<DomainError>(()=>MediaContent.CheckExtension("TaskZip",ext));
 [Fact] public void Zip_size_limit_is_explicit(){MediaContent.CheckExtension("TaskZip",".zip");Assert.Equal(256L*1024*1024,MediaContent.Limit("TaskZip"));}
 [Theory][InlineData(false,false)][InlineData(false,true)][InlineData(true,false)]
 public void Review_returns_only_selected_text_and_whole_question_status(bool right,bool empty){
  var a=new Option{Text="SECRET-CORRECT",Correct=true};var b=new Option{Text="SELECTED-WRONG"};var q=new Question{Text="question",Guidance="post-submit-guidance",Options=[a,b]};var s=new Section{Type="SectionTest"};
  var attempt=new Attempt{SectionId=s.Id,SubmittedAt=DateTime.UtcNow,Questions=Json.Write(new[]{q}),Answers=Json.Write(new Dictionary<Guid,List<Guid>>{{q.Id,empty?[]:[right?a.Id:b.Id]}})};
  using var parsed=JsonDocument.Parse(Json.Write(ExperienceEndpoints.Review(attempt,new(){FinalTest=s})));var item=parsed.RootElement.GetProperty("questions")[0];
  Assert.Equal(right&&!empty,item.GetProperty("correct").GetBoolean());Assert.False(item.TryGetProperty("options",out _));
  var selected=item.GetProperty("selectedAnswers");Assert.Equal(empty?0:1,selected.GetArrayLength());
  foreach(var option in selected.EnumerateArray())Assert.False(option.TryGetProperty("correct",out _));
  if(!right)Assert.DoesNotContain(a.Text,item.ToString());
  Assert.Equal(right?JsonValueKind.Null:JsonValueKind.String,item.GetProperty("guidance").ValueKind);
 }
 [Fact] public void Student_definition_does_not_leak_zip_pool_or_flags(){var s=new Section{Type="Task",TaskMode="ZipPool",TaskVariants=[new(){Name="HIDDEN-NAME",FlagHash="HIDDEN-FLAG-HASH",AssetId=Guid.NewGuid(),Sha256="HIDDEN-FILE-HASH"}]};var text=Json.Write(PlayEndpoints.PublicSection(s));Assert.DoesNotContain("HIDDEN",text);Assert.DoesNotContain("taskVariants",text);Assert.Contains("ZipPool",text);}
 [Fact] public void Zip_pool_publish_requires_a_flag_for_each_file(){var s=new Section{Title="ZIP",Type="Task",TaskMode="ZipPool",Points=10,TaskVariants=[new(){AssetId=Guid.NewGuid()}]};var d=new Definition{Modules=[new(){Name="module",Points=10,Sections=[s]}]};var l=new Lab{Name="lab",TotalPoints=10};Assert.NotEmpty(Rules.Validate(l,d,true));s.TaskVariants[0].FlagHash=new string('a',64);Assert.Empty(Rules.Validate(l,d,true));}
 [Fact] public void Zip_pool_rejects_repeated_asset(){var id=Guid.NewGuid();var s=new Section{Title="ZIP",Type="Task",TaskMode="ZipPool",Points=10,TaskVariants=[new(){AssetId=id,FlagHash=new string('a',64)},new(){AssetId=id,FlagHash=new string('b',64)}]};Assert.NotEmpty(Rules.Validate(new(){Name="lab",TotalPoints=10},new(){Modules=[new(){Name="module",Points=10,Sections=[s]}]},true));}
}
