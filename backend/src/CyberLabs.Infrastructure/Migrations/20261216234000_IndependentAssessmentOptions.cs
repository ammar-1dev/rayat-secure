using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
#nullable disable
namespace CyberLabs.Infrastructure.Migrations;
[DbContext(typeof(AppDb))]
[Migration("20261216234000_IndependentAssessmentOptions")]
public partial class IndependentAssessmentOptions : Migration {
 protected override void Up(MigrationBuilder b){b.AddColumn<bool>(name:"Timed",table:"Attempts",type:"boolean",nullable:true);b.AddColumn<bool>(name:"RequireAllAnswers",table:"Attempts",type:"boolean",nullable:false,defaultValue:false);}
 protected override void Down(MigrationBuilder b){b.DropColumn(name:"Timed",table:"Attempts");b.DropColumn(name:"RequireAllAnswers",table:"Attempts");}
 protected override void BuildTargetModel(ModelBuilder b)=>new TargetSnapshotBuilder().Build(b);
 private sealed class TargetSnapshotBuilder:AppDbModelSnapshot {public void Build(ModelBuilder b)=>base.BuildModel(b);}
}
