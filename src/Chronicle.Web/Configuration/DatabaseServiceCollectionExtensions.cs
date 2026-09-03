using Chronicle.Web.Data;
using Chronicle.Web.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Configuration;

public static class DatabaseServiceCollectionExtensions
{
    public static IServiceCollection AddChronicleDatabase(
        this IServiceCollection services, IConfiguration configuration)
    {
        var options = new DatabaseOptions();
        configuration.GetSection(DatabaseOptions.SectionName).Bind(options);

        var connectionString =
            configuration.GetConnectionString(options.ConnectionStringName)
            ?? configuration.GetConnectionString("Chronicle")
            ?? throw new InvalidOperationException(
                $"No connection string configured for provider '{options.Provider}'. " +
                $"Add '{options.ConnectionStringName}' (or 'Chronicle') under ConnectionStrings.");

        services.AddDbContext<AppDbContext>(db =>
            ConfigureProvider(db, options.Provider, connectionString));

        switch (options.Provider)
        {
            case DatabaseProvider.Postgres:
                services.AddScoped<ISceneSearchProvider, PostgresSceneSearchProvider>();
                services.AddSingleton<IDatabaseBackupStrategy, NoOpBackupStrategy>();
                break;
            case DatabaseProvider.SqlServer:
                services.AddScoped<ISceneSearchProvider, SqlServerSceneSearchProvider>();
                services.AddSingleton<IDatabaseBackupStrategy, NoOpBackupStrategy>();
                break;
            default:
                services.AddScoped<ISceneSearchProvider, SqliteSceneSearchProvider>();
                services.AddSingleton<IDatabaseBackupStrategy, SqliteBackupStrategy>();
                break;
        }

        return services;
    }

    /// <summary>
    /// Applies the provider-specific EF configuration. Shared by runtime registration and
    /// the design-time factory so both resolve the same provider and migrations assembly.
    /// </summary>
    public static void ConfigureProvider(
        DbContextOptionsBuilder db, DatabaseProvider provider, string connectionString)
    {
        switch (provider)
        {
            case DatabaseProvider.Postgres:
                db.UseNpgsql(connectionString,
                    x => x.MigrationsAssembly(DatabaseOptions.PostgresMigrationsAssembly));
                break;
            case DatabaseProvider.SqlServer:
                db.UseSqlServer(connectionString,
                    x => x.MigrationsAssembly(DatabaseOptions.SqlServerMigrationsAssembly));
                break;
            default:
                // Explicit busy timeout (seconds) so a write lock retries instead of throwing
                // SQLITE_BUSY immediately when a request collides with, e.g., the backup job.
                var sqliteConnectionString = connectionString.Contains("Timeout", StringComparison.OrdinalIgnoreCase)
                    ? connectionString
                    : new SqliteConnectionStringBuilder(connectionString) { DefaultTimeout = 10 }.ConnectionString;
                db.UseSqlite(sqliteConnectionString,
                    x => x.MigrationsAssembly(DatabaseOptions.SqliteMigrationsAssembly));
                break;
        }
    }
}
