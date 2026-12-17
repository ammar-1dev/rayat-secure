using CyberLabs.Api;
using CyberLabs.Domain;
using Microsoft.Extensions.Configuration;
namespace CyberLabs.Tests;
public class PooledFlagContentTests {
 readonly IConfiguration cfg=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{{"Security:FlagKey",new string('K',64)}}).Build();
 [Fact] public void NewVariantObjectiveHashesContentAndRetainsModeOnEdit(){var f=new TaskFlagObjective{NewFlag="secret_value"};ContentAuthoring.PrepareFlags([f],[],cfg,contentOnly:true);Assert.True(f.FlagContentOnly);Assert.Null(f.NewFlag);Assert.Equal(Security.HashFlag(cfg["Security:FlagKey"]!,"secret_value"),f.FlagHash);var copy=new TaskFlagObjective{Id=f.Id,FlagContentOnly=false};ContentAuthoring.PrepareFlags([copy],[f],cfg,contentOnly:true);Assert.True(copy.FlagContentOnly);Assert.Equal(f.FlagHash,copy.FlagHash);}
 [Fact] public void OldObjectiveKeepsLegacyModeAndHash(){var old=new TaskFlagObjective{FlagHash=new string('A',64)};var copy=new TaskFlagObjective{Id=old.Id,FlagContentOnly=true};ContentAuthoring.PrepareFlags([copy],[old],cfg,contentOnly:true);Assert.False(copy.FlagContentOnly);Assert.Equal(old.FlagHash,copy.FlagHash);}
 [Theory][InlineData("rayat{abc}","rayat",true)][InlineData("wrong{abc}","rayat",false)][InlineData("abc","rayat",false)][InlineData("rayat{}","rayat",false)][InlineData("rayat{a{b}}","rayat",false)] public void PrefixMustMatchExactly(string input,string prefix,bool valid){Assert.Equal(valid,FlagStandard.TryExtract(input,prefix,out var content));if(valid)Assert.Equal("abc",content);}
 [Fact] public void PooledHintUsesAssignedPrefix(){Assert.Equal("team{***-**}",FlagHints.WithPrefix("flag{***-**}","team"));}
}
