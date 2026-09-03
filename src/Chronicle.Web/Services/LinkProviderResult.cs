namespace Chronicle.Web.Services;

/// <summary>Outcome of linking an additional provider to an already-signed-in User.</summary>
public enum LinkProviderResult
{
    Linked,
    AlreadyLinkedToYou,

    /// <summary>The (Provider, ProviderKey) pair already belongs to a different User; never re-linked automatically.</summary>
    AlreadyLinkedToAnotherUser
}
