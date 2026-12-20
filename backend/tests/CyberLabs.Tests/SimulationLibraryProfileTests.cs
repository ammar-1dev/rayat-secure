using CyberLabs.Domain;
namespace CyberLabs.Tests;

public class SimulationLibraryProfileTests {
 static SimulationLibraryProfile Profile() => new(){Name="محاكي الدالة",Usage="Training"};
 static LocalReferenceLink Reference() => new(){AssetId=Guid.NewGuid(),SourcePdfAssetId=Guid.NewGuid(),Title="دليل C++",Purpose=ReferenceRules.Learning};
 [Fact] public void OptionalReferenceAndBothSupportedUsesValidate(){var p=Profile();Assert.Empty(SimulationLibraryProfileRules.Validate(p));p.Usage="Assessment";p.Reference=Reference();Assert.Empty(SimulationLibraryProfileRules.Validate(p));}
 [Theory][InlineData("")][InlineData("   ")] public void NameIsRequired(string name){var p=Profile();p.Name=name;Assert.NotEmpty(SimulationLibraryProfileRules.Validate(p));}
 [Fact] public void InvalidUsageAndOversizedFieldsAreRejected(){var p=Profile();p.Name=new string('x',121);p.Description=new string('x',4001);p.Usage="Other";Assert.Equal(3,SimulationLibraryProfileRules.Validate(p).Count);}
 [Fact] public void ReferenceMustBeAnApprovedLearningPdfLinkWithoutLabSectionScope(){var p=Profile();var r=Reference();p.Reference=r;r.SourcePdfAssetId=null;Assert.NotEmpty(SimulationLibraryProfileRules.Validate(p));r.SourcePdfAssetId=Guid.NewGuid();r.Purpose=ReferenceRules.Grading;Assert.NotEmpty(SimulationLibraryProfileRules.Validate(p));r.Purpose=ReferenceRules.Learning;r.SectionIds.Add(Guid.NewGuid());Assert.NotEmpty(SimulationLibraryProfileRules.Validate(p));}
 [Fact] public void ValidationDoesNotImplyAssetOwnership(){var p=Profile();p.Reference=Reference();Assert.Empty(SimulationLibraryProfileRules.Validate(p)); /* Ownership and provenance require a separate database check. */}
}

public class SimulationLibraryProfileSchemaTests {
 [Fact] public void MigrationAddsNullablePackageScopeAndProfileWithoutReplacingExistingAssets(){
  var options=new Microsoft.EntityFrameworkCore.DbContextOptionsBuilder<CyberLabs.Infrastructure.AppDb>();
  Microsoft.EntityFrameworkCore.NpgsqlDbContextOptionsBuilderExtensions.UseNpgsql(options,"Host=localhost;Database=unused;Username=unused;Password=unused");
  using var db=new CyberLabs.Infrastructure.AppDb(options.Options);
  var migrator=Microsoft.EntityFrameworkCore.Infrastructure.AccessorExtensions.GetService<Microsoft.EntityFrameworkCore.Migrations.IMigrator>(db);
  var sql=migrator.GenerateScript("20261220000000_SimulationEvents","20261221000000_SimulationLibraryProfile");
  Assert.Contains("ADD \"LibraryProfile\" jsonb",sql);Assert.Contains("ADD \"SimulationPackageId\" uuid",sql);
  Assert.Contains("FOREIGN KEY (\"SimulationPackageId\") REFERENCES \"SimulationPackages\"",sql);
  Assert.DoesNotContain("DROP TABLE",sql);
 }
}

public class SimulationLibraryAssetPolicyTests {
 [Fact] public void BothLinkedFilesAreProtectedButUnlinkedFilesCanBeRemoved(){
  var reference=new LocalReferenceLink{AssetId=Guid.NewGuid(),SourcePdfAssetId=Guid.NewGuid(),Title="مرجع",Purpose=ReferenceRules.Learning};
  var profile=Json.Write(new SimulationLibraryProfile{Name="محاكي",Usage="Training",Reference=reference});
  Assert.False(SimulationLibraryAssetPolicy.CanDelete(profile,reference.AssetId));
  Assert.False(SimulationLibraryAssetPolicy.CanDelete(profile,reference.SourcePdfAssetId!.Value));
  Assert.True(SimulationLibraryAssetPolicy.CanDelete(profile,Guid.NewGuid()));
  Assert.True(SimulationLibraryAssetPolicy.CanDelete(null,reference.AssetId));
 }
 [Fact] public void CorruptAndIncompleteProfilesDenyDeletion(){
  Assert.False(SimulationLibraryAssetPolicy.CanDelete("not json",Guid.NewGuid()));
  Assert.False(SimulationLibraryAssetPolicy.CanDelete("null",Guid.NewGuid()));
  Assert.False(SimulationLibraryAssetPolicy.CanDelete("{}",Guid.NewGuid()));
 }
}
