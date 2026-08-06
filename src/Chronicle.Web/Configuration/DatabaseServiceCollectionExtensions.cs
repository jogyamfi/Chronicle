using Chronicle.Web.Data;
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
        {
            switch (options.Provider)
            {
                case DatabaseProvider.Postgres:
                    db.UseNpgsql(connectionString,
                        x => x.MigrationsAssembly(options.MigrationsAssembly));
                    break;
                case DatabaseProvider.SqlServer:
                    db.UseSqlServer(connectionString,
                        x => x.MigrationsAssembly(options.MigrationsAssembly));
                    break;
                default:
                    db.UseSqlite(connectionString,
                        x => x.MigrationsAssembly(options.MigrationsAssembly));
                    break;
            }
        });

        return services;
    }
}
