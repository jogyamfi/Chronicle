using Chronicle.Web.Configuration;
using Chronicle.Web.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Chronicle.Tests.Services;

public class LocalAdminAuthenticatorTests
{
    private const string Password = "s3cret-dev-password";

    private static LocalAdminAuthenticator Build(Action<LocalAdminOptions>? configure = null)
    {
        var localAdmin = new LocalAdminOptions
        {
            Enabled = true,
            Email = "admin@localhost",
            DisplayName = "Local Admin",
            PasswordHash = PasswordHasher.Hash(Password),
        };
        configure?.Invoke(localAdmin);

        var options = Options.Create(new Chronicle.Web.Configuration.AuthenticationOptions { LocalAdmin = localAdmin });
        return new LocalAdminAuthenticator(options, NullLogger<LocalAdminAuthenticator>.Instance);
    }

    [Fact]
    public void Validate_SucceedsWithCorrectCredentials()
    {
        var sut = Build();

        Assert.Equal(LocalAdminSignInResult.Success, sut.Validate("admin@localhost", Password));
    }

    [Fact]
    public void Validate_IsCaseInsensitiveOnEmailButNotPassword()
    {
        var sut = Build();

        Assert.Equal(LocalAdminSignInResult.Success, sut.Validate("ADMIN@localhost", Password));
        Assert.Equal(LocalAdminSignInResult.InvalidCredentials, sut.Validate("admin@localhost", Password.ToUpperInvariant()));
    }

    [Fact]
    public void Validate_RejectsWrongPasswordAndUnknownEmail()
    {
        var sut = Build();

        Assert.Equal(LocalAdminSignInResult.InvalidCredentials, sut.Validate("admin@localhost", "wrong"));
        Assert.Equal(LocalAdminSignInResult.InvalidCredentials, sut.Validate("someone@else.com", Password));
    }

    [Fact]
    public void Validate_IsDisabledUnlessEnabledAndFullyConfigured()
    {
        Assert.False(Build(o => o.Enabled = false).IsEnabled);
        Assert.False(Build(o => o.PasswordHash = null).IsEnabled);

        Assert.Equal(LocalAdminSignInResult.Disabled, Build(o => o.Enabled = false).Validate("admin@localhost", Password));
        Assert.Equal(LocalAdminSignInResult.Disabled, Build(o => o.PasswordHash = "").Validate("admin@localhost", Password));
    }

    [Fact]
    public void Validate_LocksOutAfterTooManyFailures_AndRejectsTheCorrectPasswordWhileLockedOut()
    {
        var sut = Build(o => o.MaxFailedAttempts = 3);

        Assert.Equal(LocalAdminSignInResult.InvalidCredentials, sut.Validate("admin@localhost", "wrong"));
        Assert.Equal(LocalAdminSignInResult.InvalidCredentials, sut.Validate("admin@localhost", "wrong"));
        Assert.Equal(LocalAdminSignInResult.LockedOut, sut.Validate("admin@localhost", "wrong"));

        Assert.Equal(LocalAdminSignInResult.LockedOut, sut.Validate("admin@localhost", Password));
    }

    [Fact]
    public void Validate_ResetsTheFailureCountAfterASuccess()
    {
        var sut = Build(o => o.MaxFailedAttempts = 3);

        sut.Validate("admin@localhost", "wrong");
        sut.Validate("admin@localhost", "wrong");
        Assert.Equal(LocalAdminSignInResult.Success, sut.Validate("admin@localhost", Password));

        // Counter cleared, so the next two failures must not trip the lockout.
        Assert.Equal(LocalAdminSignInResult.InvalidCredentials, sut.Validate("admin@localhost", "wrong"));
        Assert.Equal(LocalAdminSignInResult.InvalidCredentials, sut.Validate("admin@localhost", "wrong"));
    }
}
