using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ragtime.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCollections : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Collections",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false, collation: "Latin1_General_100_CI_AS_SC"),
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Collections", x => x.Id);
                });

            // Nullable until every existing document has been given a collection.
            migrationBuilder.AddColumn<Guid>(
                name: "CollectionId",
                table: "Documents",
                type: "uniqueidentifier",
                nullable: true);

            MoveDocumentsIntoCollections(migrationBuilder);

            migrationBuilder.AlterColumn<Guid>(
                name: "CollectionId",
                table: "Documents",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Documents_CollectionId",
                table: "Documents",
                column: "CollectionId");

            migrationBuilder.CreateIndex(
                name: "IX_Collections_Name",
                table: "Collections",
                column: "Name",
                unique: true,
                filter: "[SessionId] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Collections_SessionId_Name",
                table: "Collections",
                columns: new[] { "SessionId", "Name" },
                unique: true,
                filter: "[SessionId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_Collections_CollectionId",
                table: "Documents",
                column: "CollectionId",
                principalTable: "Collections",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <summary>The samples go into their collection and each visitor's uploads into "My documents".</summary>
        private static void MoveDocumentsIntoCollections(MigrationBuilder migrationBuilder) =>
            migrationBuilder.Sql(
                """
                INSERT INTO Collections (Id, Name, SessionId, CreatedAt)
                SELECT '0198e9a0-0000-7000-8000-000000000001', N'EU AI Act', NULL, SYSDATETIMEOFFSET()
                WHERE EXISTS (SELECT 1 FROM Documents WHERE SessionId IS NULL);

                INSERT INTO Collections (Id, Name, SessionId, CreatedAt)
                SELECT NEWID(), N'My documents', SessionId, MIN(CreatedAt)
                FROM Documents
                WHERE SessionId IS NOT NULL
                GROUP BY SessionId;

                UPDATE Documents
                SET CollectionId = Collections.Id
                FROM Documents
                INNER JOIN Collections
                    ON Collections.SessionId = Documents.SessionId
                    OR (Collections.SessionId IS NULL AND Documents.SessionId IS NULL);
                """);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Documents_Collections_CollectionId",
                table: "Documents");

            migrationBuilder.DropTable(
                name: "Collections");

            migrationBuilder.DropIndex(
                name: "IX_Documents_CollectionId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "CollectionId",
                table: "Documents");
        }
    }
}
