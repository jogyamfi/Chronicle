namespace Chronicle.Web.Models;

/// <summary>A social-provider identity linked to a <see cref="User"/>. (Provider, ProviderKey) is the durable identity, not email.</summary>
public class UserLogin : BaseEntity
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public string Provider { get; set; } = string.Empty;
    public string ProviderKey { get; set; } = string.Empty;
    public string? ProviderEmail { get; set; }
    public bool EmailVerified { get; set; }
    public DateTime LinkedAt { get; set; }
}
