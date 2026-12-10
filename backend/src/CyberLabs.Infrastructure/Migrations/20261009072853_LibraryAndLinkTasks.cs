using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CyberLabs.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LibraryAndLinkTasks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "TemplateAssetId",
                table: "TaskAssignments",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<string>(
                name: "TargetUrl",
                table: "TaskAssignments",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "LibraryCategories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    ParentId = table.Column<Guid>(type: "uuid", nullable: true),
                    Order = table.Column<int>(type: "integer", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LibraryCategories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LibraryCategories_LibraryCategories_ParentId",
                        column: x => x.ParentId,
                        principalTable: "LibraryCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LibraryCategoryProposals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorId = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParentId = table.Column<Guid>(type: "uuid", nullable: true),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Order = table.Column<int>(type: "integer", nullable: false),
                    BaseVersion = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    Reason = table.Column<string>(type: "text", nullable: false),
                    ReviewerId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LibraryCategoryProposals", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LibraryCategoryProposals_Users_AuthorId",
                        column: x => x.AuthorId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LibraryUploads",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Bytes = table.Column<long>(type: "bigint", nullable: false),
                    Received = table.Column<long>(type: "bigint", nullable: false),
                    State = table.Column<string>(type: "text", nullable: false),
                    Sha256 = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LibraryUploads", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LibraryUploads_Users_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LibraryItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    CurrentRevisionId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LibraryItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LibraryItems_Users_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LibraryRevisions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorId = table.Column<Guid>(type: "uuid", nullable: false),
                    UploadId = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    BaseRevisionId = table.Column<Guid>(type: "uuid", nullable: true),
                    Title = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    Reason = table.Column<string>(type: "text", nullable: false),
                    ReviewerId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LibraryRevisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LibraryRevisions_LibraryCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "LibraryCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LibraryRevisions_LibraryItems_ItemId",
                        column: x => x.ItemId,
                        principalTable: "LibraryItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LibraryRevisions_LibraryUploads_UploadId",
                        column: x => x.UploadId,
                        principalTable: "LibraryUploads",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LibraryRevisions_Users_AuthorId",
                        column: x => x.AuthorId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LibraryCategories_ParentId",
                table: "LibraryCategories",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "IX_LibraryCategoryProposals_AuthorId",
                table: "LibraryCategoryProposals",
                column: "AuthorId");

            migrationBuilder.CreateIndex(
                name: "IX_LibraryCategoryProposals_Status",
                table: "LibraryCategoryProposals",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_LibraryItems_CurrentRevisionId",
                table: "LibraryItems",
                column: "CurrentRevisionId");

            migrationBuilder.CreateIndex(
                name: "IX_LibraryItems_OwnerId",
                table: "LibraryItems",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_LibraryRevisions_AuthorId",
                table: "LibraryRevisions",
                column: "AuthorId");

            migrationBuilder.CreateIndex(
                name: "IX_LibraryRevisions_CategoryId",
                table: "LibraryRevisions",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_LibraryRevisions_ItemId",
                table: "LibraryRevisions",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_LibraryRevisions_Status_CreatedAt",
                table: "LibraryRevisions",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_LibraryRevisions_UploadId",
                table: "LibraryRevisions",
                column: "UploadId");

            migrationBuilder.CreateIndex(
                name: "IX_LibraryUploads_OwnerId_State",
                table: "LibraryUploads",
                columns: new[] { "OwnerId", "State" });

            migrationBuilder.AddForeignKey(
                name: "FK_LibraryItems_LibraryRevisions_CurrentRevisionId",
                table: "LibraryItems",
                column: "CurrentRevisionId",
                principalTable: "LibraryRevisions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LibraryItems_LibraryRevisions_CurrentRevisionId",
                table: "LibraryItems");

            migrationBuilder.DropTable(
                name: "LibraryCategoryProposals");

            migrationBuilder.DropTable(
                name: "LibraryRevisions");

            migrationBuilder.DropTable(
                name: "LibraryCategories");

            migrationBuilder.DropTable(
                name: "LibraryItems");

            migrationBuilder.DropTable(
                name: "LibraryUploads");

            migrationBuilder.DropColumn(
                name: "TargetUrl",
                table: "TaskAssignments");

            migrationBuilder.AlterColumn<Guid>(
                name: "TemplateAssetId",
                table: "TaskAssignments",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
