using Chronicle.Web.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Chronicle.Web.Data;

/// <summary>
/// Base <c>dotnet ef</c> design-time factory. Each provider's migrations project derives a
/// concrete factory that fixes <see cref="Provider"/>; that concrete type lives in the
/// migrations assembly so EF discovers it when that project is the startup project.
/// The connection string is read from Chronicle.Web's appsettings (a sibling folder under
/// src/) and can be overridden with <c>dotnet ef ... --connection "..."</c>.
/// </summary>
public abstract class DesignTimeDbContextFactoryBase : IDesignTimeDbContextFactory<AppDbContext>
{
    protected abstract DatabaseProvider Provider { get; }

    public AppDbContext CreateDbContext(string[] args)
    {
        var webDir = Path.GetFullPath(
            Path.Combine(Directory.GetCurrentDirectory(), "..", "Chronicle.Web"));
        var basePath = Directory.Exists(webDir) ? webDir : Directory.GetCurrentDirectory();

        var config = new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var options = new DatabaseOptions { Provider = Provider };

        var connectionString =
            config.GetConnectionString(options.ConnectionStringName)
            ?? config.GetConnectionString("Chronicle")
            ?? DefaultDesignConnection(Provider);

        var builder = new DbContextOptionsBuilder<AppDbContext>();
        DatabaseServiceCollectionExtensions.ConfigureProvider(builder, Provider, connectionString);
        return new AppDbContext(builder.Options);
    }

    // Placeholders so `migrations add` (which never connects) works without configuration.
    private static string DefaultDesignConnection(DatabaseProvider provider) => provider switch
    {
        DatabaseProvider.Postgres =>
            "Host=localhost;Database=chronicle;Username=postgres;Password=postgres",
        DatabaseProvider.SqlServer =>
            "Server=(localdb)\\MSSQLLocalDB;Database=Chronicle;Trusted_Connection=True;TrustServerCertificate=True",
        _ => "Data Source=chronicle.db"
    };
}
