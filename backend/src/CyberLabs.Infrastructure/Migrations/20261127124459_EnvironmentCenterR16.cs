using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CyberLabs.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EnvironmentCenterR16 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CatalogExerciseId",
                table: "ManagedSessions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExerciseSnapshot",
                table: "ManagedSessions",
                type: "jsonb",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.CreateTable(
                name: "EnvironmentExercises",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FamilyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    TemplateId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    FlagsJson = table.Column<string>(type: "jsonb", nullable: false),
                    Verifier = table.Column<string>(type: "text", nullable: false),
                    Active = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EnvironmentExercises", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EnvironmentExercises_ManagedTemplates_TemplateId",
                        column: x => x.TemplateId,
                        principalTable: "ManagedTemplates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EnvironmentExercises_Users_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ManagedSessions_CatalogExerciseId",
                table: "ManagedSessions",
                column: "CatalogExerciseId");

            migrationBuilder.CreateIndex(
                name: "IX_EnvironmentExercises_FamilyId_Version",
                table: "EnvironmentExercises",
                columns: new[] { "FamilyId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EnvironmentExercises_OwnerId",
                table: "EnvironmentExercises",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_EnvironmentExercises_TemplateId",
                table: "EnvironmentExercises",
                column: "TemplateId");

            migrationBuilder.AddForeignKey(
                name: "FK_ManagedSessions_EnvironmentExercises_CatalogExerciseId",
                table: "ManagedSessions",
                column: "CatalogExerciseId",
                principalTable: "EnvironmentExercises",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ManagedSessions_EnvironmentExercises_CatalogExerciseId",
                table: "ManagedSessions");

            migrationBuilder.DropTable(
                name: "EnvironmentExercises");

            migrationBuilder.DropIndex(
                name: "IX_ManagedSessions_CatalogExerciseId",
                table: "ManagedSessions");

            migrationBuilder.DropColumn(
                name: "CatalogExerciseId",
                table: "ManagedSessions");

            migrationBuilder.DropColumn(
                name: "ExerciseSnapshot",
                table: "ManagedSessions");
        }
    }
}
