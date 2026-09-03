using Chronicle.Web.Configuration;
using Microsoft.Extensions.Options;

namespace Chronicle.Web.Services;

public enum LocalAdminSignInResult
{
    Success,
    InvalidCredentials,

    /// <summary>Too many recent failures; retry after the lockout window.</summary>
    LockedOut,

    /// <summary>No usable local admin is configured, so password sign-in is not offered at all.</summary>
    Disabled
}

public interface ILocalAdminAuthenticator
{
    bool IsEnabled { get; }

    LocalAdminSignInResult Validate(string? email, string? password);
}

/// <summary>
/// Validates the single configured break-glass admin credential. Failure counting is in-memory, so
/// it is per-process rather than cluster-wide — enough to blunt online guessing of the one account
/// that can sign in without a social provider.
/// </summary>
public class LocalAdminAuthenticator : ILocalAdminAuthenticator
{
    // Verified when the submitted email doesn't match, so a wrong email costs the same time as a
    // wrong password and can't be used to discover the admin's address.
    private static readonly string DecoyHash = PasswordHasher.Hash(Guid.NewGuid().ToString("N"));

    private readonly LocalAdminOptions _options;
    private readonly ILogger<LocalAdminAuthenticator> _logger;
    private readonly object _gate = new();

    private int _failedAttempts;
    private DateTimeOffset? _lockedOutUntil;

    public LocalAdminAuthenticator(IOptions<AuthenticationOptions> options, ILogger<LocalAdminAuthenticator> logger)
    {
        _options = options.Value.LocalAdmin;
        _logger = logger;
    }

    public bool IsEnabled => _options.IsUsable;

    public LocalAdminSignInResult Validate(string? email, string? password)
    {
        if (!_options.IsUsable)
        {
            return LocalAdminSignInResult.Disabled;
        }

        lock (_gate)
        {
            if (_lockedOutUntil is { } until && DateTimeOffset.UtcNow < until)
            {
                _logger.LogWarning("Local admin sign-in rejected: locked out until {LockedOutUntil}.", until);
                return LocalAdminSignInResult.LockedOut;
            }
        }

        var emailMatches = string.Equals(email?.Trim(), _options.Email.Trim(), StringComparison.OrdinalIgnoreCase);
        var passwordMatches = PasswordHasher.Verify(password ?? string.Empty, emailMatches ? _options.PasswordHash : DecoyHash);

        if (emailMatches && passwordMatches)
        {
            lock (_gate)
            {
                _failedAttempts = 0;
                _lockedOutUntil = null;
            }

            _logger.LogInformation("Local admin signed in.");
            return LocalAdminSignInResult.Success;
        }

        lock (_gate)
        {
            _failedAttempts++;
            if (_failedAttempts >= _options.MaxFailedAttempts)
            {
                _lockedOutUntil = DateTimeOffset.UtcNow.AddMinutes(_options.LockoutMinutes);
                _failedAttempts = 0;
                _logger.LogWarning("Local admin locked out until {LockedOutUntil} after repeated failures.", _lockedOutUntil);
                return LocalAdminSignInResult.LockedOut;
            }
        }

        _logger.LogWarning("Failed local admin sign-in attempt.");
        return LocalAdminSignInResult.InvalidCredentials;
    }
}
