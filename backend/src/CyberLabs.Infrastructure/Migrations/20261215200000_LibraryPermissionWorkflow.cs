using CyberLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CyberLabs.Infrastructure.Migrations;

[DbContext(typeof(AppDb))]
[Migration("20261215200000_LibraryPermissionWorkflow")]
public partial class LibraryPermissionWorkflow : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "CreatedWithoutApproval",
            table: "LibraryCategoryProposals",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.CreateTable(
            name: "LibraryPermissions",
            columns: table => new
            {
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                CanContribute = table.Column<bool>(type: "boolean", nullable: false),
                CanCreateCategories = table.Column<bool>(type: "boolean", nullable: false),
                Revision = table.Column<int>(type: "integer", nullable: false),
                ChangedById = table.Column<Guid>(type: "uuid", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LibraryPermissions", x => x.UserId);
                table.ForeignKey(
                    name: "FK_LibraryPermissions_Users_ChangedById",
                    column: x => x.ChangedById,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_LibraryPermissions_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_LibraryPermissions_ChangedById",
            table: "LibraryPermissions",
            column: "ChangedById");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "LibraryPermissions");
        migrationBuilder.DropColumn(name: "CreatedWithoutApproval", table: "LibraryCategoryProposals");
    }

    protected override void BuildTargetModel(ModelBuilder modelBuilder)
    {
        new TargetSnapshotBuilder().Build(modelBuilder);
    }

    private sealed class TargetSnapshotBuilder : AppDbModelSnapshot
    {
        public void Build(ModelBuilder modelBuilder) => base.BuildModel(modelBuilder);
    }
}
