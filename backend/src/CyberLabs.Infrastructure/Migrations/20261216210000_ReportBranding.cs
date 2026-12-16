using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
#nullable disable
namespace CyberLabs.Infrastructure.Migrations;
[DbContext(typeof(AppDb))]
[Migration("20261216210000_ReportBranding")]
public partial class AddReportBranding : Migration {
 protected override void Up(MigrationBuilder b)=>b.CreateTable(name:"ReportBranding",columns:t=>new { Id=t.Column<int>(type:"integer",nullable:false), Enabled=t.Column<bool>(type:"boolean",nullable:false), LogoPng=t.Column<byte[]>(type:"bytea",nullable:false) },constraints:t=>t.PrimaryKey("PK_ReportBranding",x=>x.Id));
 protected override void Down(MigrationBuilder b)=>b.DropTable(name:"ReportBranding");
 protected override void BuildTargetModel(ModelBuilder b)=>new TargetSnapshotBuilder().Build(b);
 private sealed class TargetSnapshotBuilder:AppDbModelSnapshot {public void Build(ModelBuilder b)=>base.BuildModel(b);}
}
