using Microsoft.Extensions.Options;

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
/// Runs a provider-specific database backup (see <see cref="IDatabaseBackupStrategy"/>) on
/// application start and graceful shutdown.
/// </summary>
public class DatabaseBackupService : IHostedService
{
    private readonly IDatabaseBackupStrategy _strategy;
    private readonly BackupOptions _options;

    public DatabaseBackupService(IDatabaseBackupStrategy strategy, IOptions<BackupOptions> options)
    {
        _strategy = strategy;
        _options = options.Value;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        if (_options.Enabled)
        {
            _strategy.Backup("startup");
        }
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        if (_options.Enabled)
        {
            _strategy.Backup("shutdown");
        }
        return Task.CompletedTask;
    }
}
