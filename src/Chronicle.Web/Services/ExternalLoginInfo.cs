namespace Chronicle.Web.Services;

/// <summary>Raw identity read from the external cookie after a successful provider callback, before provisioning.</summary>
public record ExternalLoginInfo(
    string Provider,
    string ProviderKey,
    string? Email,
    bool EmailVerified,
    string DisplayName,
    string? AvatarUrl);
