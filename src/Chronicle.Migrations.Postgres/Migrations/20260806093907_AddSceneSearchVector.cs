using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chronicle.Migrations.Postgres.Migrations
{
    /// <inheritdoc />
    public partial class AddSceneSearchVector : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Stored generated tsvector over Scene Title/Synopsis/Content, indexed with GIN.
            migrationBuilder.Sql(@"
ALTER TABLE ""Scenes"" ADD COLUMN ""SearchVector"" tsvector
    GENERATED ALWAYS AS (
        to_tsvector('english',
            coalesce(""Title"", '') || ' ' ||
            coalesce(""Synopsis"", '') || ' ' ||
            coalesce(""Content"", ''))
    ) STORED;");

            migrationBuilder.Sql(@"
CREATE INDEX ""IX_Scenes_SearchVector"" ON ""Scenes"" USING GIN (""SearchVector"");");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"DROP INDEX IF EXISTS ""IX_Scenes_SearchVector"";");
            migrationBuilder.Sql(@"ALTER TABLE ""Scenes"" DROP COLUMN IF EXISTS ""SearchVector"";");
        }
    }
}
