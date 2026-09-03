using Chronicle.Web.Models;

namespace Chronicle.Web.Services;

/// <summary>Why ResolveOrProvisionAsync refused to sign the caller in.</summary>
public enum ProvisioningRejectionReason
{
    /// <summary>RegistrationMode is InviteOnly and no matching unexpired Invitation was found.</summary>
    InviteRequired,

    /// <summary>RegistrationMode is Closed and no matching account already exists.</summary>
    RegistrationClosed,

    /// <summary>AllowedEmailDomains is non-empty and the login's email (or lack of one) isn't on it.</summary>
    DomainNotAllowed,

    /// <summary>The matched account's Status is Disabled.</summary>
    AccountDisabled
}

/// <summary>Outcome of resolving or provisioning a local User for an external login.</summary>
public abstract record ProvisioningResult
{
    private ProvisioningResult()
    {
    }

    /// <summary>The user is provisioned/found and allowed to sign in immediately.</summary>
    public sealed record SignedIn(User User) : ProvisioningResult;

    /// <summary>The account exists (or was just created) with Status = PendingApproval.</summary>
    public sealed record PendingApproval : ProvisioningResult;

    /// <summary>Sign-in was refused; Reason indicates which Account/* page to redirect to.</summary>
    public sealed record Rejected(ProvisioningRejectionReason Reason) : ProvisioningResult;
}
