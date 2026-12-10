using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CyberLabs.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FlexibleTargetingAndNotificationsR10 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AudienceId",
                table: "Courseworks",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "GroupCreationPermissions",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Enabled = table.Column<bool>(type: "boolean", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    ChangedById = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GroupCreationPermissions", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_GroupCreationPermissions_Users_ChangedById",
                        column: x => x.ChangedById,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GroupCreationPermissions_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "NotificationCategories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: true),
                    Name = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    NormalizedName = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Icon = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Active = table.Column<bool>(type: "boolean", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationCategories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NotificationCategories_Users_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TargetAudiences",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Context = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FrozenAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TargetAudiences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TargetAudiences_Users_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ManualNotifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SenderId = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    AudienceId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CategoryName = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Icon = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Title = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Body = table.Column<string>(type: "character varying(12000)", maxLength: 12000, nullable: false),
                    ReplyKind = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Options = table.Column<string>(type: "jsonb", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ManualNotifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ManualNotifications_NotificationCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "NotificationCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ManualNotifications_TargetAudiences_AudienceId",
                        column: x => x.AudienceId,
                        principalTable: "TargetAudiences",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ManualNotifications_Users_SenderId",
                        column: x => x.SenderId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TargetAudienceGroups",
                columns: table => new
                {
                    AudienceId = table.Column<Guid>(type: "uuid", nullable: false),
                    GroupId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    Count = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TargetAudienceGroups", x => new { x.AudienceId, x.GroupId });
                    table.ForeignKey(
                        name: "FK_TargetAudienceGroups_StudentGroups_GroupId",
                        column: x => x.GroupId,
                        principalTable: "StudentGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TargetAudienceGroups_TargetAudiences_AudienceId",
                        column: x => x.AudienceId,
                        principalTable: "TargetAudiences",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TargetAudienceMembers",
                columns: table => new
                {
                    AudienceId = table.Column<Guid>(type: "uuid", nullable: false),
                    StudentId = table.Column<Guid>(type: "uuid", nullable: false),
                    SelectedDirectly = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TargetAudienceMembers", x => new { x.AudienceId, x.StudentId });
                    table.ForeignKey(
                        name: "FK_TargetAudienceMembers_TargetAudiences_AudienceId",
                        column: x => x.AudienceId,
                        principalTable: "TargetAudiences",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TargetAudienceMembers_Users_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ManualNotificationRecipients",
                columns: table => new
                {
                    NotificationId = table.Column<Guid>(type: "uuid", nullable: false),
                    StudentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReadAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RespondedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    SelectedOptions = table.Column<string>(type: "jsonb", nullable: false),
                    ReplyText = table.Column<string>(type: "character varying(5000)", maxLength: 5000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ManualNotificationRecipients", x => new { x.NotificationId, x.StudentId });
                    table.ForeignKey(
                        name: "FK_ManualNotificationRecipients_ManualNotifications_Notificati~",
                        column: x => x.NotificationId,
                        principalTable: "ManualNotifications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ManualNotificationRecipients_Users_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "NotificationCategories",
                columns: new[] { "Id", "Active", "CreatedAt", "Icon", "Name", "NormalizedName", "OwnerId", "Revision" },
                values: new object[,]
                {
                    { new Guid("7c8e5dde-8c66-45fc-808e-5c9dc8bb493a"), true, new DateTime(2026, 11, 19, 0, 0, 0, 0, DateTimeKind.Utc), "important", "مهم", "مهم", null, 1 },
                    { new Guid("847adcd5-5292-4df9-acd9-ae1bbbd72f06"), true, new DateTime(2026, 11, 19, 0, 0, 0, 0, DateTimeKind.Utc), "task", "مهمة", "مهمة", null, 1 },
                    { new Guid("9dc787ca-8724-43ec-b22e-e9eb9265092b"), true, new DateTime(2026, 11, 19, 0, 0, 0, 0, DateTimeKind.Utc), "note", "ملاحظة", "ملاحظة", null, 1 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Courseworks_AudienceId",
                table: "Courseworks",
                column: "AudienceId");

            migrationBuilder.CreateIndex(
                name: "IX_GroupCreationPermissions_ChangedById",
                table: "GroupCreationPermissions",
                column: "ChangedById");

            migrationBuilder.CreateIndex(
                name: "IX_ManualNotificationRecipients_StudentId_ReadAt",
                table: "ManualNotificationRecipients",
                columns: new[] { "StudentId", "ReadAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ManualNotifications_AudienceId",
                table: "ManualNotifications",
                column: "AudienceId");

            migrationBuilder.CreateIndex(
                name: "IX_ManualNotifications_CategoryId",
                table: "ManualNotifications",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_ManualNotifications_CreatedAt",
                table: "ManualNotifications",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_ManualNotifications_SenderId_RequestId",
                table: "ManualNotifications",
                columns: new[] { "SenderId", "RequestId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NotificationCategories_NormalizedName",
                table: "NotificationCategories",
                column: "NormalizedName",
                unique: true,
                filter: "\"Active\" = TRUE");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationCategories_OwnerId",
                table: "NotificationCategories",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_TargetAudienceGroups_GroupId",
                table: "TargetAudienceGroups",
                column: "GroupId");

            migrationBuilder.CreateIndex(
                name: "IX_TargetAudienceMembers_StudentId",
                table: "TargetAudienceMembers",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_TargetAudiences_OwnerId",
                table: "TargetAudiences",
                column: "OwnerId");

            migrationBuilder.AddForeignKey(
                name: "FK_Courseworks_TargetAudiences_AudienceId",
                table: "Courseworks",
                column: "AudienceId",
                principalTable: "TargetAudiences",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
            // Final replies and sent messages are immutable even if a future endpoint
            // accidentally attempts to update them. ReadAt may still be set independently.
            migrationBuilder.Sql("""
                CREATE FUNCTION rayat_r10_final_reply() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                  IF OLD."RespondedAt" IS NOT NULL AND (
                    NEW."RespondedAt" IS DISTINCT FROM OLD."RespondedAt" OR
                    NEW."SelectedOptions" IS DISTINCT FROM OLD."SelectedOptions" OR
                    NEW."ReplyText" IS DISTINCT FROM OLD."ReplyText" OR
                    NEW."NotificationId" IS DISTINCT FROM OLD."NotificationId" OR
                    NEW."StudentId" IS DISTINCT FROM OLD."StudentId") THEN
                    RAISE EXCEPTION 'A final notification reply cannot be replaced' USING ERRCODE = '23514';
                  END IF;
                  RETURN NEW;
                END $$;
                CREATE TRIGGER trg_r10_final_reply BEFORE UPDATE ON "ManualNotificationRecipients"
                  FOR EACH ROW EXECUTE FUNCTION rayat_r10_final_reply();
                CREATE FUNCTION rayat_r10_sent_message() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                  RAISE EXCEPTION 'A sent manual notification is immutable' USING ERRCODE = '23514';
                END $$;
                CREATE TRIGGER trg_r10_sent_message BEFORE UPDATE ON "ManualNotifications"
                  FOR EACH ROW EXECUTE FUNCTION rayat_r10_sent_message();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS rayat_r10_final_reply() CASCADE; DROP FUNCTION IF EXISTS rayat_r10_sent_message() CASCADE;");
            migrationBuilder.DropForeignKey(
                name: "FK_Courseworks_TargetAudiences_AudienceId",
                table: "Courseworks");

            migrationBuilder.DropTable(
                name: "GroupCreationPermissions");

            migrationBuilder.DropTable(
                name: "ManualNotificationRecipients");

            migrationBuilder.DropTable(
                name: "TargetAudienceGroups");

            migrationBuilder.DropTable(
                name: "TargetAudienceMembers");

            migrationBuilder.DropTable(
                name: "ManualNotifications");

            migrationBuilder.DropTable(
                name: "NotificationCategories");

            migrationBuilder.DropTable(
                name: "TargetAudiences");

            migrationBuilder.DropIndex(
                name: "IX_Courseworks_AudienceId",
                table: "Courseworks");

            migrationBuilder.DropColumn(
                name: "AudienceId",
                table: "Courseworks");
        }
    }
}
