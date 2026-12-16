using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace CyberLabs.Infrastructure.Migrations;

[DbContext(typeof(AppDb))]
[Migration("20261216000000_LibraryDirectPublication")]
public partial class LibraryDirectPublication : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.AddColumn<bool>(name: "CanPublishWithoutReview", table: "LibraryPermissions", type: "boolean", nullable: false, defaultValue: false);
    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropColumn(name: "CanPublishWithoutReview", table: "LibraryPermissions");
    protected override void BuildTargetModel(ModelBuilder modelBuilder) => new TargetSnapshotBuilder().Build(modelBuilder);
    private sealed class TargetSnapshotBuilder : AppDbModelSnapshot { public void Build(ModelBuilder modelBuilder) => base.BuildModel(modelBuilder); }
}
