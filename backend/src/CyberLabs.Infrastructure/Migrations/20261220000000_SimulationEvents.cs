using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
#nullable disable
namespace CyberLabs.Infrastructure.Migrations;
[DbContext(typeof(AppDb))]
[Migration("20261220000000_SimulationEvents")]
public partial class SimulationEvents : Migration {
 protected override void Up(MigrationBuilder b){
  b.CreateTable(name:"SimulationEvents",columns:t=>new{
   Id=t.Column<Guid>(type:"uuid",nullable:false),
   CreatedAt=t.Column<DateTime>(type:"timestamp with time zone",nullable:false),
   SessionId=t.Column<Guid>(type:"uuid",nullable:false),
   Sequence=t.Column<int>(type:"integer",nullable:false),
   Kind=t.Column<string>(type:"text",nullable:false),
   Input=t.Column<string>(type:"text",nullable:false),
   Output=t.Column<string>(type:"text",nullable:false)
  },constraints:t=>{t.PrimaryKey("PK_SimulationEvents",x=>x.Id);t.ForeignKey("FK_SimulationEvents_SimulationSessions_SessionId",x=>x.SessionId,"SimulationSessions","Id",onDelete:ReferentialAction.Cascade);});
  b.CreateIndex(name:"IX_SimulationEvents_SessionId_Sequence",table:"SimulationEvents",columns:new[]{"SessionId","Sequence"},unique:true);
 }
 protected override void Down(MigrationBuilder b)=>b.DropTable(name:"SimulationEvents");
 protected override void BuildTargetModel(ModelBuilder b)=>new TargetSnapshotBuilder().Build(b);
 private sealed class TargetSnapshotBuilder:AppDbModelSnapshot {public void Build(ModelBuilder b)=>base.BuildModel(b);}
}
