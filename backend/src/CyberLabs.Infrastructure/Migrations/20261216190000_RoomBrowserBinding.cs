using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
#nullable disable
namespace CyberLabs.Infrastructure.Migrations;
[DbContext(typeof(AppDb))]
[Migration("20261216190000_RoomBrowserBinding")]
public partial class RoomBrowserBinding : Migration {
 protected override void Up(MigrationBuilder b) {
  b.AddColumn<bool>(name:"BindBrowser",table:"Rooms",type:"boolean",nullable:false,defaultValue:false);
  b.AddColumn<Guid>(name:"BoundBrowserId",table:"Members",type:"uuid",nullable:true);
 }
 protected override void Down(MigrationBuilder b) {
  b.DropColumn(name:"BoundBrowserId",table:"Members");
  b.DropColumn(name:"BindBrowser",table:"Rooms");
 }
 protected override void BuildTargetModel(ModelBuilder b)=>new TargetSnapshotBuilder().Build(b);
 private sealed class TargetSnapshotBuilder:AppDbModelSnapshot { public void Build(ModelBuilder b)=>base.BuildModel(b); }
}
