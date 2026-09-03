using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chronicle.Migrations.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class RemoveDemoSeed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Scenes",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Chapters",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Parts",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Books",
                keyColumn: "Id",
                keyValue: 1);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Books",
                columns: new[] { "Id", "CoverImagePath", "CreatedAt", "Description", "Genre", "Subtitle", "Title", "UpdatedAt", "WordCountTarget", "WorkspaceId" },
                values: new object[] { 1, null, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "This sample Book was created on first run. Edit or delete it to begin your own manuscript.", "Fantasy", "A Chronicle sample project", "My First Book", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 80000, 0 });

            migrationBuilder.InsertData(
                table: "Parts",
                columns: new[] { "Id", "BookId", "CreatedAt", "SortOrder", "Status", "Synopsis", "Title", "UpdatedAt", "WorkspaceId" },
                values: new object[] { 1, 1, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 0, 0, "The opening movement of the story.", "Part One", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 0 });

            migrationBuilder.InsertData(
                table: "Chapters",
                columns: new[] { "Id", "BookId", "CreatedAt", "PartId", "SortOrder", "Status", "Synopsis", "Title", "UpdatedAt", "WordCountTarget", "WorkspaceId" },
                values: new object[] { 1, 1, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 1, 0, 0, "Where it all begins.", "Chapter One", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 0 });

            migrationBuilder.InsertData(
                table: "Scenes",
                columns: new[] { "Id", "ChapterId", "Content", "CreatedAt", "PointOfView", "SortOrder", "Status", "Synopsis", "TimelinePosition", "Title", "UpdatedAt", "WordCountTarget", "WorkspaceId" },
                values: new object[] { 1, 1, "# Opening Scene\n\nStart writing here...", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 0, 0, "The very first index card.", null, "Opening Scene", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 0 });
        }
    }
}
