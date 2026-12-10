using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CyberLabs.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InterfaceRefinementsR3 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "StudyProgram",
                table: "Users",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "Bachelor");

            migrationBuilder.AddColumn<string>(
                name: "StudyProgram",
                table: "IdentityRequests",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "Bachelor");

            migrationBuilder.CreateTable(
                name: "AuthAssistances",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    IssuedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConsumedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthAssistances", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuthAssistances_Users_IssuedBy",
                        column: x => x.IssuedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AuthAssistances_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AuthAssistances_ExpiresAt",
                table: "AuthAssistances",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_AuthAssistances_IssuedBy",
                table: "AuthAssistances",
                column: "IssuedBy");

            migrationBuilder.CreateIndex(
                name: "IX_AuthAssistances_TokenHash",
                table: "AuthAssistances",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuthAssistances_UserId",
                table: "AuthAssistances",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AuthAssistances");

            migrationBuilder.DropColumn(
                name: "StudyProgram",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "StudyProgram",
                table: "IdentityRequests");
        }
    }
}
