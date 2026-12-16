using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
#nullable disable
namespace CyberLabs.Infrastructure.Migrations;
[DbContext(typeof(AppDb))]
[Migration("20261216200000_SectionActivityTracking")]
public partial class SectionActivityTracking : Migration {
 protected override void Up(MigrationBuilder b) {
  b.CreateTable(name:"SectionActivities",columns:t=>new { RunId=t.Column<Guid>(type:"uuid",nullable:false), SectionId=t.Column<Guid>(type:"uuid",nullable:false), EnteredAt=t.Column<DateTime>(type:"timestamp with time zone",nullable:true), CompletedAt=t.Column<DateTime>(type:"timestamp with time zone",nullable:true) },constraints:t=>{t.PrimaryKey("PK_SectionActivities",x=>new{x.RunId,x.SectionId});t.ForeignKey("FK_SectionActivities_Runs_RunId",x=>x.RunId,"Runs","Id",onDelete:ReferentialAction.Restrict);});
 }
 protected override void Down(MigrationBuilder b)=>b.DropTable(name:"SectionActivities");
 protected override void BuildTargetModel(ModelBuilder b)=>new TargetSnapshotBuilder().Build(b);
 private sealed class TargetSnapshotBuilder:AppDbModelSnapshot {public void Build(ModelBuilder b)=>base.BuildModel(b);}
}
