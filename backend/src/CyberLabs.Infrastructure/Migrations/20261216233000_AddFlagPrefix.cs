using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
#nullable disable
namespace CyberLabs.Infrastructure.Migrations;
[DbContext(typeof(AppDb))]
[Migration("20261216233000_AddFlagPrefix")]
public partial class AddFlagPrefix : Migration {
 protected override void Up(MigrationBuilder b){b.AddColumn<string>(name:"FlagPrefix",table:"ReportBranding",type:"text",nullable:false,defaultValue:"rayat");b.AddColumn<string>(name:"FlagPrefix",table:"ManagedSessions",type:"text",nullable:true);b.AddColumn<string>(name:"FlagPrefix",table:"TaskAssignments",type:"text",nullable:true);}
 protected override void Down(MigrationBuilder b){b.DropColumn(name:"FlagPrefix",table:"ReportBranding");b.DropColumn(name:"FlagPrefix",table:"ManagedSessions");b.DropColumn(name:"FlagPrefix",table:"TaskAssignments");}
 protected override void BuildTargetModel(ModelBuilder b)=>new TargetSnapshotBuilder().Build(b);
 private sealed class TargetSnapshotBuilder:AppDbModelSnapshot {public void Build(ModelBuilder b)=>base.BuildModel(b);}
}
