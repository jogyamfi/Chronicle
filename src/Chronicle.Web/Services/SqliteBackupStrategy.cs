using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace Chronicle.Web.Services;

/// <summary>
/// Copies the SQLite database to a timestamped file using the online-backup API (safe while
/// the database is in use), then prunes to the newest <see cref="BackupOptions.MaxBackups"/>.
/// </summary>
public class SqliteBackupStrategy : IDatabaseBackupStrategy
{
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<SqliteBackupStrategy> _logger;
    private readonly BackupOptions _options;
    private readonly string? _databasePath;

    public SqliteBackupStrategy(
        IConfiguration configuration,
        IWebHostEnvironment env,
        ILogger<SqliteBackupStrategy> logger,
        IOptions<BackupOptions> options)
    {
        _env = env;
        _logger = logger;
        _options = options.Value;

        var connectionString = configuration.GetConnectionString("Chronicle_Sqlite")
            ?? configuration.GetConnectionString("Chronicle");
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            var dataSource = new SqliteConnectionStringBuilder(connectionString).DataSource;
            if (!string.IsNullOrWhiteSpace(dataSource))
            {
                _databasePath = Path.IsPathRooted(dataSource)
                    ? dataSource
                    : Path.Combine(_env.ContentRootPath, dataSource);
            }
        }
    }

    public void Backup(string trigger)
    {
        if (string.IsNullOrWhiteSpace(_databasePath))
        {
            return;
        }

        if (!File.Exists(_databasePath))
        {
            _logger.LogInformation("Skipping {Trigger} backup: database file not found at {Path}.", trigger, _databasePath);
            return;
        }

        try
        {
            var backupDir = Path.IsPathRooted(_options.Directory)
                ? _options.Directory
                : Path.Combine(_env.ContentRootPath, _options.Directory);
            Directory.CreateDirectory(backupDir);

            var fileName = $"chronicle-{DateTime.Now:yyyyMMdd-HHmmss}-{trigger}.db";
            var destinationPath = Path.Combine(backupDir, fileName);

            using (var source = new SqliteConnection($"Data Source={_databasePath}"))
            using (var destination = new SqliteConnection($"Data Source={destinationPath}"))
            {
                source.Open();
                destination.Open();
                source.BackupDatabase(destination);
            }

            _logger.LogInformation("Database backup written to {Path}.", destinationPath);
            Prune(backupDir);
        }
        catch (Exception ex)
        {
            // A failed backup must never prevent the app from starting or stopping.
            _logger.LogError(ex, "Database {Trigger} backup failed.", trigger);
        }
    }

    private void Prune(string backupDir)
    {
        if (_options.MaxBackups <= 0)
        {
            return;
        }

        var backups = new DirectoryInfo(backupDir)
            .GetFiles("chronicle-*.db")
            .OrderByDescending(f => f.LastWriteTimeUtc)
            .Skip(_options.MaxBackups);

        foreach (var old in backups)
        {
            try
            {
                old.Delete();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not delete old backup {Path}.", old.FullName);
            }
        }
    }
}
