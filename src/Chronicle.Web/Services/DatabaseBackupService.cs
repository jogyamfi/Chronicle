using Microsoft.Data.Sqlite;

namespace Chronicle.Web.Services;

public class BackupOptions
{
    public bool Enabled { get; set; } = true;
    /// <summary>Backup folder, relative to the content root (or an absolute path).</summary>
    public string Directory { get; set; } = "backups";
    /// <summary>Number of most-recent backups to keep; older ones are pruned.</summary>
    public int MaxBackups { get; set; } = 10;
}

/// <summary>
/// Copies the SQLite database to a timestamped file in the backup folder on application
/// start and graceful shutdown, using the SQLite online-backup API (safe while in use).
/// </summary>
public class DatabaseBackupService : IHostedService
{
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<DatabaseBackupService> _logger;
    private readonly BackupOptions _options;
    private readonly string? _databasePath;

    public DatabaseBackupService(
        IConfiguration configuration,
        IWebHostEnvironment env,
        ILogger<DatabaseBackupService> logger)
    {
        _env = env;
        _logger = logger;
        _options = configuration.GetSection("Backup").Get<BackupOptions>() ?? new BackupOptions();

        var connectionString = configuration.GetConnectionString("Chronicle");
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

    public Task StartAsync(CancellationToken cancellationToken)
    {
        Backup("startup");
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        Backup("shutdown");
        return Task.CompletedTask;
    }

    private void Backup(string trigger)
    {
        if (!_options.Enabled || string.IsNullOrWhiteSpace(_databasePath))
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
