namespace Chronicle.Web.Models;

/// <summary>Status for structural containers (Part, Chapter).</summary>
public enum WorkStatus
{
    Draft = 0,
    InProgress = 1,
    Complete = 2
}

/// <summary>Status for a Scene, including revision state.</summary>
public enum SceneStatus
{
    Draft = 0,
    InProgress = 1,
    Complete = 2,
    NeedsRevision = 3
}

public enum CharacterRole
{
    Protagonist = 0,
    Antagonist = 1,
    Supporting = 2,
    Minor = 3
}

/// <summary>The kind of entity a polymorphic Note is attached to.</summary>
public enum NoteEntityType
{
    Book = 0,
    Part = 1,
    Chapter = 2,
    Scene = 3,
    Character = 4,
    Location = 5
}

/// <summary>Lifecycle state of a User account.</summary>
public enum UserStatus
{
    Active = 0,
    PendingApproval = 1,
    Disabled = 2
}

/// <summary>A User's permission level within a Workspace.</summary>
public enum WorkspaceRole
{
    Owner = 0,
    Editor = 1,
    Viewer = 2
}
