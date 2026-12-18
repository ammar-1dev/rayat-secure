using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
#nullable disable
namespace CyberLabs.Infrastructure.Migrations;
[DbContext(typeof(AppDb))]
[Migration("20261219000000_ReportInstitution")]
public partial class ReportInstitution : Migration {
 protected override void Up(MigrationBuilder b)=>b.AddColumn<string>(name:"Institution",table:"ReportBranding",type:"text",nullable:false,defaultValue:"");
 protected override void Down(MigrationBuilder b)=>b.DropColumn(name:"Institution",table:"ReportBranding");
 protected override void BuildTargetModel(ModelBuilder b)=>new TargetSnapshotBuilder().Build(b);
 private sealed class TargetSnapshotBuilder:AppDbModelSnapshot {public void Build(ModelBuilder b)=>base.BuildModel(b);}
}
