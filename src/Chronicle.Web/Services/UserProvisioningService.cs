using Chronicle.Web.Configuration;
using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Chronicle.Web.Services;

public interface IUserProvisioningService
{
    /// <summary>
    /// Looks up the local User for an external login, linking or creating one as RegistrationMode
    /// allows. Creating a User also creates their personal Workspace and Owner membership.
    /// </summary>
    Task<ProvisioningResult> ResolveOrProvisionAsync(ExternalLoginInfo info, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the User row backing the configured break-glass admin, creating it (with a personal
    /// Workspace and Owner membership) on first sign-in. The caller must have already verified the
    /// password; this only materialises the account. Bypasses RegistrationMode by design.
    /// </summary>
    Task<User> ResolveOrProvisionLocalAdminAsync(string email, string displayName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Attaches an additional (Provider, ProviderKey) identity to an already-signed-in User. Never
    /// re-links a pair that already belongs to a different User — that must go through explicit
    /// unlink-then-link by the account that currently owns it.
    /// </summary>
    Task<LinkProviderResult> LinkProviderAsync(int userId, ExternalLoginInfo info, CancellationToken cancellationToken = default);
}

public class UserProvisioningService : IUserProvisioningService
{
    /// <summary>Provider name recorded on the break-glass admin's UserLogin row.</summary>
    public const string LocalProvider = "Local";

    // Providers that assert an already-verified email address; see Decision 4 in the auth plan.
    // Facebook and Twitter/X are deliberately excluded and must never auto-link by email.
    private static readonly HashSet<string> VerifiedEmailProviders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Google", "Microsoft", "LinkedIn", "Apple"
    };

    private readonly AppDbContext _db;
    private readonly AuthenticationOptions _options;

    public UserProvisioningService(AppDbContext db, IOptions<AuthenticationOptions> options)
    {
        _db = db;
        _options = options.Value;
    }

    public async Task<ProvisioningResult> ResolveOrProvisionAsync(ExternalLoginInfo info, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = NormalizeEmail(info.Email);
        var emailVerified = info.EmailVerified && VerifiedEmailProviders.Contains(info.Provider);

        var login = await _db.UserLogins
            .Include(l => l.User)
            .FirstOrDefaultAsync(l => l.Provider == info.Provider && l.ProviderKey == info.ProviderKey, cancellationToken);

        var user = login?.User;

        // Only a provider-asserted verified email may auto-link to an existing account. The link is
        // held back until the account's status is known, so a rejected sign-in never attaches an
        // identity to a disabled or not-yet-approved account.
        UserLogin? pendingLink = null;
        if (user is null && emailVerified && normalizedEmail is not null)
        {
            user = await _db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);
            if (user is not null)
            {
                pendingLink = new UserLogin
                {
                    UserId = user.Id,
                    Provider = info.Provider,
                    ProviderKey = info.ProviderKey,
                    ProviderEmail = info.Email,
                    EmailVerified = emailVerified,
                    LinkedAt = DateTime.UtcNow
                };
            }
        }

        if (user is null)
        {
            return await ProvisionNewUserAsync(info, normalizedEmail, emailVerified, cancellationToken);
        }

        if (user.Status == UserStatus.Disabled)
        {
            return new ProvisioningResult.Rejected(ProvisioningRejectionReason.AccountDisabled);
        }

        if (user.Status == UserStatus.PendingApproval)
        {
            return new ProvisioningResult.PendingApproval();
        }

        if (pendingLink is not null)
        {
            _db.UserLogins.Add(pendingLink);
        }

        user.LastLoginAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
        return new ProvisioningResult.SignedIn(user);
    }

    private async Task<ProvisioningResult> ProvisionNewUserAsync(
        ExternalLoginInfo info, string? normalizedEmail, bool emailVerified, CancellationToken cancellationToken)
    {
        if (_options.RegistrationMode == RegistrationMode.Closed)
        {
            return new ProvisioningResult.Rejected(ProvisioningRejectionReason.RegistrationClosed);
        }

        if (_options.AllowedEmailDomains.Count > 0 && !IsAllowedDomain(normalizedEmail))
        {
            return new ProvisioningResult.Rejected(ProvisioningRejectionReason.DomainNotAllowed);
        }

        Invitation? invitation = null;
        if (_options.RegistrationMode == RegistrationMode.InviteOnly)
        {
            if (normalizedEmail is null)
            {
                return new ProvisioningResult.Rejected(ProvisioningRejectionReason.InviteRequired);
            }

            invitation = await _db.Invitations.FirstOrDefaultAsync(
                i => i.Email == normalizedEmail && i.AcceptedAt == null && i.ExpiresAt > DateTime.UtcNow,
                cancellationToken);
            if (invitation is null)
            {
                return new ProvisioningResult.Rejected(ProvisioningRejectionReason.InviteRequired);
            }
        }

        var isFirstUser = !await _db.Users.AnyAsync(cancellationToken);
        var status = _options.RegistrationMode == RegistrationMode.ApprovalRequired
            ? UserStatus.PendingApproval
            : UserStatus.Active;

        // Falls back to the provider handle when the provider never returned a display name (X/Facebook).
        var displayName = string.IsNullOrWhiteSpace(info.DisplayName)
            ? $"{info.Provider} user"
            : info.DisplayName;

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var user = new User
        {
            Email = normalizedEmail,
            DisplayName = displayName,
            AvatarUrl = info.AvatarUrl,
            Status = status,
            IsAdmin = isFirstUser && _options.FirstUserBecomesAdmin,
            LastLoginAt = DateTime.UtcNow
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync(cancellationToken);

        _db.UserLogins.Add(new UserLogin
        {
            UserId = user.Id,
            Provider = info.Provider,
            ProviderKey = info.ProviderKey,
            ProviderEmail = info.Email,
            EmailVerified = emailVerified,
            LinkedAt = DateTime.UtcNow
        });

        var workspace = new Workspace { Name = $"{displayName}'s Workspace", CreatedByUserId = user.Id };
        _db.Workspaces.Add(workspace);
        await _db.SaveChangesAsync(cancellationToken);

        _db.WorkspaceMembers.Add(new WorkspaceMember
        {
            WorkspaceId = workspace.Id,
            UserId = user.Id,
            Role = WorkspaceRole.Owner,
            JoinedAt = DateTime.UtcNow
        });

        AddStarterContent(workspace.Id);

        if (invitation is not null)
        {
            invitation.AcceptedAt = DateTime.UtcNow;
            invitation.AcceptedByUserId = user.Id;
        }

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return status == UserStatus.PendingApproval
            ? new ProvisioningResult.PendingApproval()
            : new ProvisioningResult.SignedIn(user);
    }

    public async Task<User> ResolveOrProvisionLocalAdminAsync(
        string email, string displayName, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = NormalizeEmail(email)
            ?? throw new ArgumentException("Local admin email is required.", nameof(email));

        var login = await _db.UserLogins
            .Include(l => l.User)
            .FirstOrDefaultAsync(l => l.Provider == LocalProvider && l.ProviderKey == normalizedEmail, cancellationToken);

        if (login is not null)
        {
            var existing = login.User;
            // Re-asserted on every sign-in so the break-glass account can't be locked out of its own
            // admin rights by an earlier disable/demote.
            existing.IsAdmin = true;
            existing.Status = UserStatus.Active;
            existing.LastLoginAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);
            return existing;
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        // An earlier social sign-in may already own this address; adopt that account rather than
        // colliding with the unique index on User.Email.
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);
        var isNewUser = user is null;

        if (user is null)
        {
            user = new User
            {
                Email = normalizedEmail,
                DisplayName = string.IsNullOrWhiteSpace(displayName) ? "Local Admin" : displayName,
            };
            _db.Users.Add(user);
        }

        user.IsAdmin = true;
        user.Status = UserStatus.Active;
        user.LastLoginAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        _db.UserLogins.Add(new UserLogin
        {
            UserId = user.Id,
            Provider = LocalProvider,
            ProviderKey = normalizedEmail,
            ProviderEmail = normalizedEmail,
            EmailVerified = false,
            LinkedAt = DateTime.UtcNow
        });

        if (isNewUser)
        {
            var workspace = new Workspace { Name = $"{user.DisplayName}'s Workspace", CreatedByUserId = user.Id };
            _db.Workspaces.Add(workspace);
            await _db.SaveChangesAsync(cancellationToken);

            _db.WorkspaceMembers.Add(new WorkspaceMember
            {
                WorkspaceId = workspace.Id,
                UserId = user.Id,
                Role = WorkspaceRole.Owner,
                JoinedAt = DateTime.UtcNow
            });

            AddStarterContent(workspace.Id);
        }

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return user;
    }

    public async Task<LinkProviderResult> LinkProviderAsync(int userId, ExternalLoginInfo info, CancellationToken cancellationToken = default)
    {
        var existing = await _db.UserLogins.FirstOrDefaultAsync(
            l => l.Provider == info.Provider && l.ProviderKey == info.ProviderKey, cancellationToken);

        if (existing is not null)
        {
            return existing.UserId == userId ? LinkProviderResult.AlreadyLinkedToYou : LinkProviderResult.AlreadyLinkedToAnotherUser;
        }

        _db.UserLogins.Add(new UserLogin
        {
            UserId = userId,
            Provider = info.Provider,
            ProviderKey = info.ProviderKey,
            ProviderEmail = info.Email,
            EmailVerified = info.EmailVerified && VerifiedEmailProviders.Contains(info.Provider),
            LinkedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync(cancellationToken);

        return LinkProviderResult.Linked;
    }

    // Replaces the old static AppDbContext seed: a first Book so a new workspace's binder isn't
    // empty on first sign-in. WorkspaceId is set explicitly because there is no active workspace
    // accessor yet at this point in the request (the user isn't signed in until provisioning returns).
    private void AddStarterContent(int workspaceId)
    {
        var book = new Book
        {
            WorkspaceId = workspaceId,
            Title = "My First Book",
            Subtitle = "A Chronicle sample project",
            Description = "This sample Book was created on first sign-in. Edit or delete it to begin your own manuscript.",
            Genre = "Fantasy",
            WordCountTarget = 80000,
        };
        _db.Books.Add(book);

        var part = new Part
        {
            WorkspaceId = workspaceId,
            Book = book,
            Title = "Part One",
            Synopsis = "The opening movement of the story.",
            SortOrder = 0,
            Status = WorkStatus.Draft,
        };
        _db.Parts.Add(part);

        var chapter = new Chapter
        {
            WorkspaceId = workspaceId,
            Book = book,
            Part = part,
            Title = "Chapter One",
            Synopsis = "Where it all begins.",
            SortOrder = 0,
            Status = WorkStatus.Draft,
        };
        _db.Chapters.Add(chapter);

        _db.Scenes.Add(new Scene
        {
            WorkspaceId = workspaceId,
            Chapter = chapter,
            Title = "Opening Scene",
            Synopsis = "The very first index card.",
            Content = "# Opening Scene\n\nStart writing here...",
            SortOrder = 0,
            Status = SceneStatus.Draft,
        });
    }

    private bool IsAllowedDomain(string? normalizedEmail)
    {
        // An allow-list is a restriction, so an emailless login (X, some Facebook accounts) is rejected.
        if (normalizedEmail is null)
        {
            return false;
        }

        var atIndex = normalizedEmail.LastIndexOf('@');
        if (atIndex < 0)
        {
            return false;
        }

        var domain = normalizedEmail[(atIndex + 1)..];
        return _options.AllowedEmailDomains.Any(d => string.Equals(d, domain, StringComparison.OrdinalIgnoreCase));
    }

    private static string? NormalizeEmail(string? email) =>
        string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
}
