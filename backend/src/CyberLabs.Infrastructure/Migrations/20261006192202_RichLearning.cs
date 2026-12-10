using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CyberLabs.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RichLearning : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AvatarAssetId",
                table: "Users",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BackgroundId",
                table: "Users",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CompletionReason",
                table: "Runs",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "LastSavedAt",
                table: "Attempts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SavedAnswers",
                table: "Attempts",
                type: "jsonb",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "BadgeAssetId",
                table: "Achievements",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Scope",
                table: "Achievements",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "ScopeId",
                table: "Achievements",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AchievementJobs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    Processed = table.Column<int>(type: "integer", nullable: false),
                    Total = table.Column<int>(type: "integer", nullable: false),
                    FinishedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AchievementJobs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AssessmentAnswers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AttemptId = table.Column<Guid>(type: "uuid", nullable: false),
                    QuestionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Text = table.Column<string>(type: "text", nullable: false),
                    Correct = table.Column<bool>(type: "boolean", nullable: false),
                    Weight = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Selected = table.Column<string>(type: "jsonb", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssessmentAnswers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssessmentAnswers_Attempts_AttemptId",
                        column: x => x.AttemptId,
                        principalTable: "Attempts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Assets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    LabId = table.Column<Guid>(type: "uuid", nullable: true),
                    Purpose = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Mime = table.Column<string>(type: "text", nullable: false),
                    Bytes = table.Column<long>(type: "bigint", nullable: false),
                    Sha256 = table.Column<string>(type: "text", nullable: false),
                    StorageKey = table.Column<string>(type: "text", nullable: false),
                    ScanEngine = table.Column<string>(type: "text", nullable: false),
                    ScannedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DurationSeconds = table.Column<double>(type: "double precision", nullable: false),
                    Deleted = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Assets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Assets_Labs_LabId",
                        column: x => x.LabId,
                        principalTable: "Labs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Assets_Users_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LearningEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StudentId = table.Column<Guid>(type: "uuid", nullable: false),
                    RunId = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "text", nullable: false),
                    Kind = table.Column<string>(type: "text", nullable: false),
                    Evidence = table.Column<string>(type: "jsonb", nullable: false),
                    ProcessedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LearningEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LearningEvents_Runs_RunId",
                        column: x => x.RunId,
                        principalTable: "Runs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LearningEvents_Users_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PracticeResponses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RunId = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    Tries = table.Column<int>(type: "integer", nullable: false),
                    Correct = table.Column<bool>(type: "boolean", nullable: false),
                    LastWrongHash = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PracticeResponses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PracticeResponses_Runs_RunId",
                        column: x => x.RunId,
                        principalTable: "Runs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RunItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RunId = table.Column<Guid>(type: "uuid", nullable: false),
                    SectionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "text", nullable: false),
                    Points = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RunItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RunItems_Runs_RunId",
                        column: x => x.RunId,
                        principalTable: "Runs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Videos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RunId = table.Column<Guid>(type: "uuid", nullable: false),
                    BlockId = table.Column<Guid>(type: "uuid", nullable: false),
                    Nonce = table.Column<Guid>(type: "uuid", nullable: false),
                    VerifiedSeconds = table.Column<double>(type: "double precision", nullable: false),
                    Position = table.Column<double>(type: "double precision", nullable: false),
                    LastHeartbeatAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Videos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Videos_Runs_RunId",
                        column: x => x.RunId,
                        principalTable: "Runs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Backgrounds",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    AssetId = table.Column<Guid>(type: "uuid", nullable: false),
                    Active = table.Column<bool>(type: "boolean", nullable: false),
                    Order = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Backgrounds", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Backgrounds_Assets_AssetId",
                        column: x => x.AssetId,
                        principalTable: "Assets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TaskAssignments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RunId = table.Column<Guid>(type: "uuid", nullable: false),
                    SectionId = table.Column<Guid>(type: "uuid", nullable: false),
                    TemplateAssetId = table.Column<Guid>(type: "uuid", nullable: false),
                    FlagHash = table.Column<string>(type: "text", nullable: false),
                    Artifact = table.Column<string>(type: "text", nullable: false),
                    Sha256 = table.Column<string>(type: "text", nullable: false),
                    FileName = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaskAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TaskAssignments_Assets_TemplateAssetId",
                        column: x => x.TemplateAssetId,
                        principalTable: "Assets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TaskAssignments_Runs_RunId",
                        column: x => x.RunId,
                        principalTable: "Runs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Users_AvatarAssetId",
                table: "Users",
                column: "AvatarAssetId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_BackgroundId",
                table: "Users",
                column: "BackgroundId");

            migrationBuilder.CreateIndex(
                name: "IX_Achievements_BadgeAssetId",
                table: "Achievements",
                column: "BadgeAssetId");

            migrationBuilder.CreateIndex(
                name: "IX_AchievementJobs_Status",
                table: "AchievementJobs",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_AssessmentAnswers_AttemptId_QuestionId",
                table: "AssessmentAnswers",
                columns: new[] { "AttemptId", "QuestionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Assets_LabId_Purpose",
                table: "Assets",
                columns: new[] { "LabId", "Purpose" });

            migrationBuilder.CreateIndex(
                name: "IX_Assets_OwnerId",
                table: "Assets",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_Backgrounds_AssetId",
                table: "Backgrounds",
                column: "AssetId");

            migrationBuilder.CreateIndex(
                name: "IX_LearningEvents_Key",
                table: "LearningEvents",
                column: "Key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LearningEvents_RunId",
                table: "LearningEvents",
                column: "RunId");

            migrationBuilder.CreateIndex(
                name: "IX_LearningEvents_StudentId",
                table: "LearningEvents",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_PracticeResponses_RunId_ItemId",
                table: "PracticeResponses",
                columns: new[] { "RunId", "ItemId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RunItems_RunId_ItemId",
                table: "RunItems",
                columns: new[] { "RunId", "ItemId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaskAssignments_RunId_SectionId",
                table: "TaskAssignments",
                columns: new[] { "RunId", "SectionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaskAssignments_TemplateAssetId",
                table: "TaskAssignments",
                column: "TemplateAssetId");

            migrationBuilder.CreateIndex(
                name: "IX_Videos_RunId_BlockId",
                table: "Videos",
                columns: new[] { "RunId", "BlockId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Achievements_Assets_BadgeAssetId",
                table: "Achievements",
                column: "BadgeAssetId",
                principalTable: "Assets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Assets_AvatarAssetId",
                table: "Users",
                column: "AvatarAssetId",
                principalTable: "Assets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Backgrounds_BackgroundId",
                table: "Users",
                column: "BackgroundId",
                principalTable: "Backgrounds",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
            migrationBuilder.Sql(@"UPDATE ""Runs"" r SET ""CompletionReason""=CASE WHEN
 (SELECT count(*) FROM jsonb_object_keys(r.""Progress"")) >=
 COALESCE((SELECT sum(jsonb_array_length(m->'sections')) FROM jsonb_array_elements(l.""Definition""->'modules') m),0) + CASE WHEN l.""Definition""->'finalTest' IS NOT NULL AND l.""Definition""->'finalTest'<>'null'::jsonb THEN 1 ELSE 0 END
 THEN 'Completed' ELSE 'Early' END
FROM ""Labs"" l WHERE r.""LabId""=l.""Id"" AND r.""FinishedAt"" IS NOT NULL;
INSERT INTO ""AssessmentAnswers"" (""Id"",""CreatedAt"",""AttemptId"",""QuestionId"",""Text"",""Correct"",""Weight"",""Selected"")
SELECT gen_random_uuid(),a.""SubmittedAt"",a.""Id"",(q->>'id')::uuid,q->>'text',
 COALESCE((SELECT jsonb_agg(v ORDER BY v) FROM jsonb_array_elements_text(COALESCE(a.""Answers""->(q->>'id'),'[]'::jsonb)) v),'[]'::jsonb)=COALESCE((SELECT jsonb_agg(o->>'id' ORDER BY o->>'id') FROM jsonb_array_elements(q->'options') o WHERE (o->>'correct')::boolean),'[]'::jsonb),
 (q->>'weight')::numeric,COALESCE(a.""Answers""->(q->>'id'),'[]'::jsonb)
FROM ""Attempts"" a CROSS JOIN LATERAL jsonb_array_elements(a.""Questions"") q WHERE a.""SubmittedAt"" IS NOT NULL;
CREATE VIEW v_student_platform_scores AS
 SELECT u.""Id"" AS student_id,u.""Username"" AS username,COALESCE(sum(r.""Points""),0) AS points
 FROM ""Users"" u LEFT JOIN ""Runs"" r ON r.""StudentId""=u.""Id"" AND r.""RoomId"" IS NULL AND r.""FinishedAt"" IS NOT NULL WHERE u.""Role""='Student' GROUP BY u.""Id"",u.""Username"";
CREATE VIEW v_room_leaderboard AS SELECT ""RoomId"" AS room_id,""StudentId"" AS student_id,sum(""Points"") AS points FROM ""Runs"" WHERE ""RoomId"" IS NOT NULL GROUP BY ""RoomId"",""StudentId"";
CREATE VIEW v_learning_path_progress AS
 SELECT u.""Id"" AS student_id,p.""Id"" AS path_id,count(pl.""LabId"") AS total,count(r.""Id"") AS completed
 FROM ""Users"" u CROSS JOIN ""Collections"" p LEFT JOIN ""CollectionLabs"" pl ON pl.""CollectionId""=p.""Id""
 LEFT JOIN ""Runs"" r ON r.""StudentId""=u.""Id"" AND r.""LabId""=pl.""LabId"" AND r.""RoomId"" IS NULL AND r.""FinishedAt"" IS NOT NULL
 WHERE u.""Role""='Student' AND p.""Kind""='Path' GROUP BY u.""Id"",p.""Id"";
CREATE VIEW v_hardest_questions AS SELECT r.""LabId"" AS lab_id,ans.""QuestionId"" AS question_id,ans.""Text"" AS question,count(*) AS answers,count(*) FILTER(WHERE ans.""Correct"") AS correct FROM ""AssessmentAnswers"" ans JOIN ""Attempts"" a ON a.""Id""=ans.""AttemptId"" JOIN ""Runs"" r ON r.""Id""=a.""RunId"" GROUP BY r.""LabId"",ans.""QuestionId"",ans.""Text"";
CREATE VIEW v_storage_usage AS SELECT ""OwnerId"" AS owner_id,""Purpose"" AS purpose,count(*) AS files,sum(""Bytes"") AS bytes FROM ""Assets"" WHERE NOT ""Deleted"" GROUP BY ""OwnerId"",""Purpose"";
CREATE FUNCTION cyberlabs_lock_published_lab() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
 IF OLD.""FirstPublishedAt"" IS NOT NULL AND (NEW.""FirstPublishedAt"" IS DISTINCT FROM OLD.""FirstPublishedAt"" OR NEW.""Definition"" IS DISTINCT FROM OLD.""Definition"" OR NEW.""Kind"" IS DISTINCT FROM OLD.""Kind"" OR NEW.""TotalPoints"" IS DISTINCT FROM OLD.""TotalPoints"" OR NEW.""Minutes"" IS DISTINCT FROM OLD.""Minutes"" OR NEW.""Name"" IS DISTINCT FROM OLD.""Name"" OR NEW.""Description"" IS DISTINCT FROM OLD.""Description"" OR NEW.""CreatorId"" IS DISTINCT FROM OLD.""CreatorId"" OR NEW.""RoomId"" IS DISTINCT FROM OLD.""RoomId"") THEN RAISE EXCEPTION 'Published content is immutable' USING ERRCODE='23514'; END IF;
 RETURN NEW;
END $$;
CREATE TRIGGER trg_immutable_published BEFORE UPDATE ON ""Labs"" FOR EACH ROW EXECUTE FUNCTION cyberlabs_lock_published_lab();
CREATE FUNCTION cyberlabs_append_only_audit() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'Audit is append only' USING ERRCODE='55000'; END $$;
CREATE TRIGGER trg_append_only_audit BEFORE UPDATE OR DELETE ON ""Audits"" FOR EACH ROW EXECUTE FUNCTION cyberlabs_append_only_audit();
CREATE FUNCTION cyberlabs_validate_run_context() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
 IF NOT EXISTS(SELECT 1 FROM ""Users"" u WHERE u.""Id""=NEW.""StudentId"" AND u.""Role""='Student') THEN RAISE EXCEPTION 'Run owner must be a student' USING ERRCODE='23514'; END IF;
 IF NEW.""RoomId"" IS NULL AND EXISTS(SELECT 1 FROM ""Labs"" l WHERE l.""Id""=NEW.""LabId"" AND l.""RoomId"" IS NOT NULL) THEN RAISE EXCEPTION 'Private test requires room context' USING ERRCODE='23514'; END IF;
 IF NEW.""RoomId"" IS NOT NULL AND (NOT EXISTS(SELECT 1 FROM ""Members"" m WHERE m.""StudentId""=NEW.""StudentId"" AND m.""RoomId""=NEW.""RoomId"" AND m.""JoinedAt"" IS NOT NULL) OR NOT EXISTS(SELECT 1 FROM ""RoomLabs"" l WHERE l.""RoomId""=NEW.""RoomId"" AND l.""LabId""=NEW.""LabId"")) THEN RAISE EXCEPTION 'Invalid room run context' USING ERRCODE='23514'; END IF;
 RETURN NEW;
END $$;
CREATE TRIGGER trg_run_context BEFORE INSERT OR UPDATE OF ""StudentId"",""RoomId"",""LabId"" ON ""Runs"" FOR EACH ROW EXECUTE FUNCTION cyberlabs_validate_run_context();
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP VIEW IF EXISTS v_storage_usage,v_hardest_questions,v_learning_path_progress,v_room_leaderboard,v_student_platform_scores; DROP TRIGGER IF EXISTS trg_immutable_published ON \"Labs\"; DROP TRIGGER IF EXISTS trg_append_only_audit ON \"Audits\"; DROP TRIGGER IF EXISTS trg_run_context ON \"Runs\"; DROP FUNCTION IF EXISTS cyberlabs_lock_published_lab(),cyberlabs_append_only_audit(),cyberlabs_validate_run_context();");

            migrationBuilder.DropForeignKey(
                name: "FK_Achievements_Assets_BadgeAssetId",
                table: "Achievements");

            migrationBuilder.DropForeignKey(
                name: "FK_Users_Assets_AvatarAssetId",
                table: "Users");

            migrationBuilder.DropForeignKey(
                name: "FK_Users_Backgrounds_BackgroundId",
                table: "Users");

            migrationBuilder.DropTable(
                name: "AchievementJobs");

            migrationBuilder.DropTable(
                name: "AssessmentAnswers");

            migrationBuilder.DropTable(
                name: "Backgrounds");

            migrationBuilder.DropTable(
                name: "LearningEvents");

            migrationBuilder.DropTable(
                name: "PracticeResponses");

            migrationBuilder.DropTable(
                name: "RunItems");

            migrationBuilder.DropTable(
                name: "TaskAssignments");

            migrationBuilder.DropTable(
                name: "Videos");

            migrationBuilder.DropTable(
                name: "Assets");

            migrationBuilder.DropIndex(
                name: "IX_Users_AvatarAssetId",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_BackgroundId",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Achievements_BadgeAssetId",
                table: "Achievements");

            migrationBuilder.DropColumn(
                name: "AvatarAssetId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "BackgroundId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "CompletionReason",
                table: "Runs");

            migrationBuilder.DropColumn(
                name: "LastSavedAt",
                table: "Attempts");

            migrationBuilder.DropColumn(
                name: "SavedAnswers",
                table: "Attempts");

            migrationBuilder.DropColumn(
                name: "BadgeAssetId",
                table: "Achievements");

            migrationBuilder.DropColumn(
                name: "Scope",
                table: "Achievements");

            migrationBuilder.DropColumn(
                name: "ScopeId",
                table: "Achievements");
        }
    }
}
