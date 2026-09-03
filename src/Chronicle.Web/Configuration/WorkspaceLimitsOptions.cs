namespace Chronicle.Web.Configuration;

/// <summary>Abuse-mitigation caps for public signup; a workspace's own owner can still request a raise out-of-band.</summary>
public class WorkspaceLimitsOptions
{
    public const string SectionName = "WorkspaceLimits";

    public int MaxBooksPerWorkspace { get; set; } = 200;
}
