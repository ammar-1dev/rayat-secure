using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CyberLabs.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MonitoringHeartbeat07 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "TrackingLost",
                table: "Attempts",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_Attempts_Restricted_TrackingLost_TrackingAt",
                table: "Attempts",
                columns: new[] { "Restricted", "TrackingLost", "TrackingAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Attempts_Restricted_TrackingLost_TrackingAt",
                table: "Attempts");

            migrationBuilder.DropColumn(
                name: "TrackingLost",
                table: "Attempts");
        }
    }
}
