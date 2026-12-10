using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CyberLabs.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AcademicReportingR14 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ArchiveEvidence",
                table: "Attempts",
                type: "jsonb",
                nullable: false,
                defaultValue: "{}");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ArchiveEvidence",
                table: "Attempts");
        }
    }
}
