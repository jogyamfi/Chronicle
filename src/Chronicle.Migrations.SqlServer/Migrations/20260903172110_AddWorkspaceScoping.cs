using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chronicle.Migrations.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkspaceScoping : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "WorkspaceId",
                table: "WritingSessions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "WorkspaceId",
                table: "TimelineEvents",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "WorkspaceId",
                table: "Tags",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "WorkspaceId",
                table: "Snapshots",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "WorkspaceId",
                table: "SceneTags",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "WorkspaceId",
                table: "Scenes",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "WorkspaceId",
                table: "SceneLocations",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "WorkspaceId",
                table: "SceneCharacters",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "WorkspaceId",
                table: "PlotThreadScenes",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "WorkspaceId",
                table: "PlotThreads",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "WorkspaceId",
                table: "Parts",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "WorkspaceId",
                table: "Notes",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "WorkspaceId",
                table: "LocationTags",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "WorkspaceId",
                table: "Locations",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "WorkspaceId",
                table: "CharacterTags",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "WorkspaceId",
                table: "Characters",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "WorkspaceId",
                table: "ChapterTags",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "WorkspaceId",
                table: "Chapters",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "WorkspaceId",
                table: "Books",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.UpdateData(
                table: "Books",
                keyColumn: "Id",
                keyValue: 1,
                column: "WorkspaceId",
                value: 0);

            migrationBuilder.UpdateData(
                table: "Chapters",
                keyColumn: "Id",
                keyValue: 1,
                column: "WorkspaceId",
                value: 0);

            migrationBuilder.UpdateData(
                table: "Parts",
                keyColumn: "Id",
                keyValue: 1,
                column: "WorkspaceId",
                value: 0);

            migrationBuilder.UpdateData(
                table: "Scenes",
                keyColumn: "Id",
                keyValue: 1,
                column: "WorkspaceId",
                value: 0);

            migrationBuilder.CreateIndex(
                name: "IX_WritingSessions_WorkspaceId",
                table: "WritingSessions",
                column: "WorkspaceId");

            migrationBuilder.CreateIndex(
                name: "IX_Snapshots_WorkspaceId",
                table: "Snapshots",
                column: "WorkspaceId");

            migrationBuilder.CreateIndex(
                name: "IX_Scenes_WorkspaceId",
                table: "Scenes",
                column: "WorkspaceId");

            migrationBuilder.CreateIndex(
                name: "IX_Notes_WorkspaceId",
                table: "Notes",
                column: "WorkspaceId");

            migrationBuilder.CreateIndex(
                name: "IX_Chapters_WorkspaceId",
                table: "Chapters",
                column: "WorkspaceId");

            migrationBuilder.CreateIndex(
                name: "IX_Books_WorkspaceId",
                table: "Books",
                column: "WorkspaceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WritingSessions_WorkspaceId",
                table: "WritingSessions");

            migrationBuilder.DropIndex(
                name: "IX_Snapshots_WorkspaceId",
                table: "Snapshots");

            migrationBuilder.DropIndex(
                name: "IX_Scenes_WorkspaceId",
                table: "Scenes");

            migrationBuilder.DropIndex(
                name: "IX_Notes_WorkspaceId",
                table: "Notes");

            migrationBuilder.DropIndex(
                name: "IX_Chapters_WorkspaceId",
                table: "Chapters");

            migrationBuilder.DropIndex(
                name: "IX_Books_WorkspaceId",
                table: "Books");

            migrationBuilder.DropColumn(
                name: "WorkspaceId",
                table: "WritingSessions");

            migrationBuilder.DropColumn(
                name: "WorkspaceId",
                table: "TimelineEvents");

            migrationBuilder.DropColumn(
                name: "WorkspaceId",
                table: "Tags");

            migrationBuilder.DropColumn(
                name: "WorkspaceId",
                table: "Snapshots");

            migrationBuilder.DropColumn(
                name: "WorkspaceId",
                table: "SceneTags");

            migrationBuilder.DropColumn(
                name: "WorkspaceId",
                table: "Scenes");

            migrationBuilder.DropColumn(
                name: "WorkspaceId",
                table: "SceneLocations");

            migrationBuilder.DropColumn(
                name: "WorkspaceId",
                table: "SceneCharacters");

            migrationBuilder.DropColumn(
                name: "WorkspaceId",
                table: "PlotThreadScenes");

            migrationBuilder.DropColumn(
                name: "WorkspaceId",
                table: "PlotThreads");

            migrationBuilder.DropColumn(
                name: "WorkspaceId",
                table: "Parts");

            migrationBuilder.DropColumn(
                name: "WorkspaceId",
                table: "Notes");

            migrationBuilder.DropColumn(
                name: "WorkspaceId",
                table: "LocationTags");

            migrationBuilder.DropColumn(
                name: "WorkspaceId",
                table: "Locations");

            migrationBuilder.DropColumn(
                name: "WorkspaceId",
                table: "CharacterTags");

            migrationBuilder.DropColumn(
                name: "WorkspaceId",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "WorkspaceId",
                table: "ChapterTags");

            migrationBuilder.DropColumn(
                name: "WorkspaceId",
                table: "Chapters");

            migrationBuilder.DropColumn(
                name: "WorkspaceId",
                table: "Books");
        }
    }
}
