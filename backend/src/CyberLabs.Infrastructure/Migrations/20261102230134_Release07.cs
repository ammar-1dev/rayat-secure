using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CyberLabs.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Release07 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Security model changes require a fresh login, not deletion of account/result data.
            migrationBuilder.Sql("UPDATE \"Sessions\" SET \"Revoked\"=true; UPDATE \"Users\" SET \"AuthVersion\"=\"AuthVersion\"+1;");
            migrationBuilder.AddColumn<Guid>(
                name: "BrowserId",
                table: "Sessions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VerificationSecret",
                table: "Labs",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "BlockClipboard",
                table: "Attempts",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "BrowserId",
                table: "Attempts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HoldDecision",
                table: "Attempts",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "HoldUntilUtc",
                table: "Attempts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "LastWarningId",
                table: "Attempts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Restricted",
                table: "Attempts",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "SplitView",
                table: "Attempts",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "TrackingAt",
                table: "Attempts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "WarningCount",
                table: "Attempts",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "AccountPresences",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Family = table.Column<Guid>(type: "uuid", nullable: false),
                    BrowserId = table.Column<Guid>(type: "uuid", nullable: false),
                    TabHash = table.Column<string>(type: "text", nullable: false),
                    UntilUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountPresences", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_AccountPresences_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AssessmentReservations",
                columns: table => new
                {
                    BrowserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScopeId = table.Column<Guid>(type: "uuid", nullable: false),
                    StudentId = table.Column<Guid>(type: "uuid", nullable: false),
                    UntilUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssessmentReservations", x => new { x.BrowserId, x.ScopeId });
                });

            migrationBuilder.CreateTable(
                name: "AssessmentWarnings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AttemptId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    Reason = table.Column<string>(type: "text", nullable: false),
                    UntilUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Decision = table.Column<string>(type: "text", nullable: false),
                    ReviewedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssessmentWarnings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssessmentWarnings_Attempts_AttemptId",
                        column: x => x.AttemptId,
                        principalTable: "Attempts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BrowserDevices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Agent = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    LastSeenAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BrowserDevices", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LabTransferJobs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    LabId = table.Column<Guid>(type: "uuid", nullable: true),
                    UploadId = table.Column<Guid>(type: "uuid", nullable: true),
                    Kind = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    SecretCipher = table.Column<string>(type: "text", nullable: false),
                    FileKey = table.Column<string>(type: "text", nullable: false),
                    Error = table.Column<string>(type: "text", nullable: false),
                    Bytes = table.Column<long>(type: "bigint", nullable: false),
                    Sha256 = table.Column<string>(type: "text", nullable: false),
                    FinishedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LabTransferJobs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LabTransferJobs_Users_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LabTransferUploads",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Bytes = table.Column<long>(type: "bigint", nullable: false),
                    Received = table.Column<long>(type: "bigint", nullable: false),
                    State = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LabTransferUploads", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LabTransferUploads_Users_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BrowserApprovals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StudentId = table.Column<Guid>(type: "uuid", nullable: false),
                    BrowserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScopeId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScopeKind = table.Column<string>(type: "text", nullable: false),
                    State = table.Column<string>(type: "text", nullable: false),
                    ReviewedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BrowserApprovals", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BrowserApprovals_BrowserDevices_BrowserId",
                        column: x => x.BrowserId,
                        principalTable: "BrowserDevices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BrowserApprovals_Users_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AssessmentWarnings_AttemptId_EventId",
                table: "AssessmentWarnings",
                columns: new[] { "AttemptId", "EventId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AssessmentWarnings_CreatedAt",
                table: "AssessmentWarnings",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_BrowserApprovals_BrowserId",
                table: "BrowserApprovals",
                column: "BrowserId");

            migrationBuilder.CreateIndex(
                name: "IX_BrowserApprovals_StudentId_BrowserId_ScopeId",
                table: "BrowserApprovals",
                columns: new[] { "StudentId", "BrowserId", "ScopeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BrowserDevices_TokenHash",
                table: "BrowserDevices",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LabTransferJobs_OwnerId",
                table: "LabTransferJobs",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_LabTransferJobs_Status_CreatedAt",
                table: "LabTransferJobs",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_LabTransferUploads_OwnerId",
                table: "LabTransferUploads",
                column: "OwnerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AccountPresences");

            migrationBuilder.DropTable(
                name: "AssessmentReservations");

            migrationBuilder.DropTable(
                name: "AssessmentWarnings");

            migrationBuilder.DropTable(
                name: "BrowserApprovals");

            migrationBuilder.DropTable(
                name: "LabTransferJobs");

            migrationBuilder.DropTable(
                name: "LabTransferUploads");

            migrationBuilder.DropTable(
                name: "BrowserDevices");

            migrationBuilder.DropColumn(
                name: "BrowserId",
                table: "Sessions");

            migrationBuilder.DropColumn(
                name: "VerificationSecret",
                table: "Labs");

            migrationBuilder.DropColumn(
                name: "BlockClipboard",
                table: "Attempts");

            migrationBuilder.DropColumn(
                name: "BrowserId",
                table: "Attempts");

            migrationBuilder.DropColumn(
                name: "HoldDecision",
                table: "Attempts");

            migrationBuilder.DropColumn(
                name: "HoldUntilUtc",
                table: "Attempts");

            migrationBuilder.DropColumn(
                name: "LastWarningId",
                table: "Attempts");

            migrationBuilder.DropColumn(
                name: "Restricted",
                table: "Attempts");

            migrationBuilder.DropColumn(
                name: "SplitView",
                table: "Attempts");

            migrationBuilder.DropColumn(
                name: "TrackingAt",
                table: "Attempts");

            migrationBuilder.DropColumn(
                name: "WarningCount",
                table: "Attempts");
        }
    }
}
