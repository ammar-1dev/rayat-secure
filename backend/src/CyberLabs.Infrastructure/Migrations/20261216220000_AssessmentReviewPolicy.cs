using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
#nullable disable
namespace CyberLabs.Infrastructure.Migrations;
[DbContext(typeof(AppDb))]
[Migration("20261216220000_AssessmentReviewPolicy")]
public partial class AddAssessmentReviewPolicy : Migration {
 protected override void Up(MigrationBuilder b)=>b.CreateTable(name:"AssessmentReviewPolicies",columns:t=>new { LabId=t.Column<Guid>(type:"uuid",nullable:false), SectionId=t.Column<Guid>(type:"uuid",nullable:false), AllowAnswerReview=t.Column<bool>(type:"boolean",nullable:false), ChangedById=t.Column<Guid>(type:"uuid",nullable:false), ChangedAt=t.Column<DateTime>(type:"timestamp with time zone",nullable:false) },constraints:t=>{t.PrimaryKey("PK_AssessmentReviewPolicies",x=>new{x.LabId,x.SectionId});t.ForeignKey("FK_AssessmentReviewPolicies_Labs_LabId",x=>x.LabId,"Labs","Id",onDelete:ReferentialAction.Restrict);});
 protected override void Down(MigrationBuilder b)=>b.DropTable(name:"AssessmentReviewPolicies");
 protected override void BuildTargetModel(ModelBuilder b)=>new TargetSnapshotBuilder().Build(b);
 private sealed class TargetSnapshotBuilder:AppDbModelSnapshot {public void Build(ModelBuilder b)=>base.BuildModel(b);}
}
