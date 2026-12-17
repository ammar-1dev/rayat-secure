using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
#nullable disable
namespace CyberLabs.Infrastructure.Migrations;
[DbContext(typeof(AppDb))]
[Migration("20261217000000_PooledFlagContent")]
public partial class PooledFlagContent : Migration {
 protected override void Up(MigrationBuilder b)=>b.AddColumn<bool>(name:"FlagContentOnly",table:"TaskAssignments",type:"boolean",nullable:false,defaultValue:false);
 protected override void Down(MigrationBuilder b)=>b.DropColumn(name:"FlagContentOnly",table:"TaskAssignments");
 protected override void BuildTargetModel(ModelBuilder b)=>new TargetSnapshotBuilder().Build(b);
 private sealed class TargetSnapshotBuilder:AppDbModelSnapshot {public void Build(ModelBuilder b)=>base.BuildModel(b);}
}
