namespace Chronicle.Web.Configuration;

public enum DatabaseProvider
{
    Sqlite,
    Postgres,
    SqlServer
}

public class DatabaseOptions
{
    public const string SectionName = "Database";

    // Sqlite migrations still live in the web project; Phase 3 moves them to Chronicle.Migrations.Sqlite.
    public const string SqliteMigrationsAssembly = "Chronicle.Web";
    public const string PostgresMigrationsAssembly = "Chronicle.Migrations.Postgres";
    public const string SqlServerMigrationsAssembly = "Chronicle.Migrations.SqlServer";

    public DatabaseProvider Provider { get; set; } = DatabaseProvider.Sqlite;

    /// <summary>
    /// Name of the connection string for the active provider, e.g. "Chronicle_Postgres".
    /// Falls back to "Chronicle" when the per-provider entry is absent.
    /// </summary>
    public string ConnectionStringName => Provider switch
    {
        DatabaseProvider.Postgres => "Chronicle_Postgres",
        DatabaseProvider.SqlServer => "Chronicle_SqlServer",
        _ => "Chronicle_Sqlite"
    };

    public string MigrationsAssembly => Provider switch
    {
        DatabaseProvider.Postgres => PostgresMigrationsAssembly,
        DatabaseProvider.SqlServer => SqlServerMigrationsAssembly,
        _ => SqliteMigrationsAssembly
    };
}
