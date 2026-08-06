using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chronicle.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSceneFtsSearch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // FTS5 external-content index over Scene Title/Synopsis/Content, kept in sync by triggers.
            migrationBuilder.Sql(@"
CREATE VIRTUAL TABLE fts_scenes USING fts5(
    Title,
    Synopsis,
    Content,
    content='Scenes',
    content_rowid='Id'
);");

            migrationBuilder.Sql(@"
CREATE TRIGGER scenes_ai AFTER INSERT ON Scenes BEGIN
    INSERT INTO fts_scenes(rowid, Title, Synopsis, Content)
    VALUES (new.Id, new.Title, new.Synopsis, new.Content);
END;");

            migrationBuilder.Sql(@"
CREATE TRIGGER scenes_ad AFTER DELETE ON Scenes BEGIN
    INSERT INTO fts_scenes(fts_scenes, rowid, Title, Synopsis, Content)
    VALUES ('delete', old.Id, old.Title, old.Synopsis, old.Content);
END;");

            migrationBuilder.Sql(@"
CREATE TRIGGER scenes_au AFTER UPDATE ON Scenes BEGIN
    INSERT INTO fts_scenes(fts_scenes, rowid, Title, Synopsis, Content)
    VALUES ('delete', old.Id, old.Title, old.Synopsis, old.Content);
    INSERT INTO fts_scenes(rowid, Title, Synopsis, Content)
    VALUES (new.Id, new.Title, new.Synopsis, new.Content);
END;");

            // Backfill the index with any Scenes that already exist.
            migrationBuilder.Sql(@"
INSERT INTO fts_scenes(rowid, Title, Synopsis, Content)
SELECT Id, Title, Synopsis, Content FROM Scenes;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS scenes_ai;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS scenes_ad;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS scenes_au;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS fts_scenes;");
        }
    }
}
