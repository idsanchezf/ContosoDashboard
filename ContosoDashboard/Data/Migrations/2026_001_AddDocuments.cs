using Microsoft.EntityFrameworkCore.Migrations;
using System;

namespace ContosoDashboard.Data.Migrations
{
	public partial class AddDocuments : Migration
	{
		protected override void Up(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.CreateTable(
				name: "Documents",
				columns: table => new
				{
					DocumentId = table.Column<int>(nullable: false)
						.Annotation("SqlServer:Identity", "1, 1"),
					Title = table.Column<string>(maxLength: 500, nullable: false),
					Description = table.Column<string>(nullable: true),
					Category = table.Column<string>(maxLength: 200, nullable: false),
					Tags = table.Column<string>(maxLength: 1000, nullable: true),
					UploaderId = table.Column<int>(nullable: false),
					UploadDateTime = table.Column<DateTime>(nullable: false),
					FileSize = table.Column<long>(nullable: false),
					ContentType = table.Column<string>(maxLength: 255, nullable: false),
					FilePath = table.Column<string>(maxLength: 1000, nullable: false),
					AssociatedProjectId = table.Column<int>(nullable: true)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_Documents", x => x.DocumentId);
					table.ForeignKey(
						name: "FK_Documents_Users_UploaderId",
						column: x => x.UploaderId,
						principalTable: "Users",
						principalColumn: "UserId",
						onDelete: ReferentialAction.Cascade);
					table.ForeignKey(
						name: "FK_Documents_Projects_AssociatedProjectId",
						column: x => x.AssociatedProjectId,
						principalTable: "Projects",
						principalColumn: "ProjectId",
						onDelete: ReferentialAction.Restrict);
				});

			migrationBuilder.CreateTable(
				name: "DocumentShares",
				columns: table => new
				{
					DocumentShareId = table.Column<int>(nullable: false)
						.Annotation("SqlServer:Identity", "1, 1"),
					DocumentId = table.Column<int>(nullable: false),
					SharedWithUserId = table.Column<int>(nullable: true),
					SharedWithTeamId = table.Column<int>(nullable: true),
					SharedByUserId = table.Column<int>(nullable: false),
					SharedDateTime = table.Column<DateTime>(nullable: false)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_DocumentShares", x => x.DocumentShareId);
					table.ForeignKey(
						name: "FK_DocumentShares_Documents_DocumentId",
						column: x => x.DocumentId,
						principalTable: "Documents",
						principalColumn: "DocumentId",
						onDelete: ReferentialAction.Cascade);
					table.ForeignKey(
						name: "FK_DocumentShares_Users_SharedByUserId",
						column: x => x.SharedByUserId,
						principalTable: "Users",
						principalColumn: "UserId",
						onDelete: ReferentialAction.Cascade);
				});

			migrationBuilder.CreateTable(
				name: "DocumentActivityLogs",
				columns: table => new
				{
					ActivityId = table.Column<int>(nullable: false)
						.Annotation("SqlServer:Identity", "1, 1"),
					DocumentId = table.Column<int>(nullable: false),
					ActionType = table.Column<string>(maxLength: 50, nullable: false),
					PerformedByUserId = table.Column<int>(nullable: false),
					PerformedAt = table.Column<DateTime>(nullable: false),
					Metadata = table.Column<string>(nullable: true)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_DocumentActivityLogs", x => x.ActivityId);
					table.ForeignKey(
						name: "FK_DocumentActivityLogs_Documents_DocumentId",
						column: x => x.DocumentId,
						principalTable: "Documents",
						principalColumn: "DocumentId",
						onDelete: ReferentialAction.Cascade);
					table.ForeignKey(
						name: "FK_DocumentActivityLogs_Users_PerformedByUserId",
						column: x => x.PerformedByUserId,
						principalTable: "Users",
						principalColumn: "UserId",
						onDelete: ReferentialAction.Cascade);
				});

			// Indexes
			migrationBuilder.CreateIndex(
				name: "IX_Documents_UploaderId_UploadDateTime",
				table: "Documents",
				columns: new[] { "UploaderId", "UploadDateTime" });
			migrationBuilder.CreateIndex(
				name: "IX_Documents_AssociatedProjectId",
				table: "Documents",
				column: "AssociatedProjectId");
			migrationBuilder.CreateIndex(
				name: "IX_Documents_Title",
				table: "Documents",
				column: "Title");
			migrationBuilder.CreateIndex(
				name: "IX_Documents_Tags",
				table: "Documents",
				column: "Tags");
			migrationBuilder.CreateIndex(
				name: "IX_DocumentShares_DocumentId",
				table: "DocumentShares",
				column: "DocumentId");
			migrationBuilder.CreateIndex(
				name: "IX_DocumentShares_SharedByUserId",
				table: "DocumentShares",
				column: "SharedByUserId");
			migrationBuilder.CreateIndex(
				name: "IX_DocumentActivityLogs_DocumentId",
				table: "DocumentActivityLogs",
				column: "DocumentId");
			migrationBuilder.CreateIndex(
				name: "IX_DocumentActivityLogs_PerformedByUserId",
				table: "DocumentActivityLogs",
				column: "PerformedByUserId");
		}

		protected override void Down(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.DropTable(name: "DocumentActivityLogs");
			migrationBuilder.DropTable(name: "DocumentShares");
			migrationBuilder.DropTable(name: "Documents");
		}
	}
}
