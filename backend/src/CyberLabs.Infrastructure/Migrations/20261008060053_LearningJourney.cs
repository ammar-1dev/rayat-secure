using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CyberLabs.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LearningJourney : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Enrollments",
                columns: table => new
                {
                    StudentId = table.Column<Guid>(type: "uuid", nullable: false),
                    LabId = table.Column<Guid>(type: "uuid", nullable: false),
                    EnrolledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Enrollments", x => new { x.StudentId, x.LabId });
                    table.ForeignKey(
                        name: "FK_Enrollments_Labs_LabId",
                        column: x => x.LabId,
                        principalTable: "Labs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Enrollments_Users_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_LabId",
                table: "Enrollments",
                column: "LabId");
            // Preserve implicit enrollments of pre-0.4 public runs without altering runs or scores.
            migrationBuilder.Sql("""
                INSERT INTO "Enrollments" ("StudentId", "LabId", "EnrolledAt")
                SELECT "StudentId", "LabId", MIN("CreatedAt") FROM "Runs"
                WHERE "RoomId" IS NULL GROUP BY "StudentId", "LabId"
                ON CONFLICT ("StudentId", "LabId") DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Enrollments");
        }
    }
}
