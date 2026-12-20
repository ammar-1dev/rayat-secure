using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
#nullable disable
namespace CyberLabs.Infrastructure.Migrations;
[DbContext(typeof(AppDb))]
[Migration("20261221000000_SimulationLibraryProfile")]
public partial class SimulationLibraryProfileMigration : Migration {
 protected override void Up(MigrationBuilder b){
  b.AddColumn<string>(name:"LibraryProfile",table:"SimulationPackages",type:"jsonb",nullable:true);
  b.AddColumn<Guid>(name:"SimulationPackageId",table:"Assets",type:"uuid",nullable:true);
  b.CreateIndex(name:"IX_Assets_SimulationPackageId",table:"Assets",column:"SimulationPackageId");
  b.AddForeignKey(name:"FK_Assets_SimulationPackages_SimulationPackageId",table:"Assets",column:"SimulationPackageId",principalTable:"SimulationPackages",principalColumn:"Id",onDelete:ReferentialAction.Restrict);
 }
 protected override void Down(MigrationBuilder b){
  b.DropForeignKey(name:"FK_Assets_SimulationPackages_SimulationPackageId",table:"Assets");
  b.DropIndex(name:"IX_Assets_SimulationPackageId",table:"Assets");
  b.DropColumn(name:"SimulationPackageId",table:"Assets");
  b.DropColumn(name:"LibraryProfile",table:"SimulationPackages");
 }
 protected override void BuildTargetModel(ModelBuilder b)=>new TargetSnapshotBuilder().Build(b);
 private sealed class TargetSnapshotBuilder:AppDbModelSnapshot {public void Build(ModelBuilder b)=>base.BuildModel(b);}
}
