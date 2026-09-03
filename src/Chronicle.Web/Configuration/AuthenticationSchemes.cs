namespace Chronicle.Web.Configuration;

/// <summary>Cookie scheme name constants shared by the auth wiring and the Account pages.</summary>
public static class AuthenticationSchemes
{
    /// <summary>Holds a provider's raw claims between challenge and callback, before provisioning takes over (see Phase 3).</summary>
    public const string External = "External";
}
