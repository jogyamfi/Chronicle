namespace Chronicle.Web.Services;

/// <summary>Provider-specific database backup, invoked on application start and shutdown.</summary>
public interface IDatabaseBackupStrategy
{
    void Backup(string trigger);
}

/// <summary>
/// Backup strategy for providers without an in-process backup API (PostgreSQL, SQL Server).
/// Logs a one-time reminder to use native tooling instead of performing a copy.
/// </summary>
public class NoOpBackupStrategy : IDatabaseBackupStrategy
{
    private readonly ILogger<NoOpBackupStrategy> _logger;

    public NoOpBackupStrategy(ILogger<NoOpBackupStrategy> logger) => _logger = logger;

    public void Backup(string trigger)
    {
        // Warn once per run rather than on both start and shutdown.
        if (trigger == "startup")
        {
            _logger.LogWarning(
                "Automatic backups are not supported for the active database provider. " +
                "Use native backup tooling (e.g. pg_dump or BACKUP DATABASE) instead.");
        }
    }
}
