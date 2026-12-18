using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
#nullable disable
namespace CyberLabs.Infrastructure.Migrations;
[DbContext(typeof(AppDb))]
[Migration("20261218000000_RoomDurationAndOrder")]
public partial class RoomDurationAndOrder : Migration {
 protected override void Up(MigrationBuilder b) {
  b.AddColumn<int>(name:"DurationMinutes",table:"Rooms",type:"integer",nullable:false,defaultValue:120);
  b.AddColumn<string>(name:"LabOrder",table:"Rooms",type:"text",nullable:false,defaultValue:"Free");
  b.AddColumn<int>(name:"Position",table:"RoomLabs",type:"integer",nullable:false,defaultValue:0);
 }
 protected override void Down(MigrationBuilder b) {
  b.DropColumn(name:"DurationMinutes",table:"Rooms"); b.DropColumn(name:"LabOrder",table:"Rooms");b.DropColumn(name:"Position",table:"RoomLabs");
 }
 protected override void BuildTargetModel(ModelBuilder b)=>new TargetSnapshotBuilder().Build(b);
 private sealed class TargetSnapshotBuilder:AppDbModelSnapshot { public void Build(ModelBuilder b)=>base.BuildModel(b); }
}
