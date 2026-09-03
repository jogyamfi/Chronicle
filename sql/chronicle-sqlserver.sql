-- ============================================================================
-- Chronicle - SQL Server schema
-- Generated from the Chronicle.Migrations.SqlServer migrations (EF Core 8).
--
-- Cascade adjustments (vs. the SQLite/Postgres model):
-- SQL Server rejects multiple cascade paths to the same table (error 1785), so
-- the redundant paths below were switched to ON DELETE NO ACTION. The primary
-- ownership cascade (Book -> Part/Chapter/Scene and Book -> metadata) is kept,
-- so deleting a Book still removes all of its content.
--   * FK_Chapters_Parts_PartId .................. CASCADE -> NO ACTION
--   * FK_*Tags_Tags_TagId (Scene/Chapter/Character/Location) . CASCADE -> NO ACTION
--   * FK_PlotThreadScenes_PlotThreads_PlotThreadId  CASCADE -> NO ACTION
--   * FK_SceneCharacters_Characters_CharacterId . CASCADE -> NO ACTION
--   * FK_SceneLocations_Locations_LocationId .... CASCADE -> NO ACTION
--   * FK_TimelineEvents_{Scene,Character,Location} SET NULL -> NO ACTION
--   * FK_Workspaces_Users_CreatedByUserId ........ CASCADE -> NO ACTION
--   * FK_Invitations_Users_CreatedByUserId ....... CASCADE -> NO ACTION
--   * FK_Invitations_Users_AcceptedByUserId ...... CASCADE -> NO ACTION
--
-- Consequence: on SQL Server, deleting a *secondary* parent that still has
-- dependents (a Tag/PlotThread in use, a Character/Location referenced by a
-- scene, or a Scene/Character/Location referenced by a timeline event, or a
-- Part that still has chapters) is blocked; remove or reassign those rows first.
-- The Workspaces/Invitations NO ACTION FKs exist to avoid a diamond: Users ->
-- WorkspaceMembers is already a cascade path, and Users -> Workspaces ->
-- WorkspaceMembers would be a second one to the same table (error 1785).
-- ============================================================================

IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
GO

CREATE TABLE [Books] (
    [Id] int NOT NULL IDENTITY,
    [Title] nvarchar(300) NOT NULL,
    [Subtitle] nvarchar(max) NULL,
    [Description] nvarchar(max) NULL,
    [CoverImagePath] nvarchar(max) NULL,
    [Genre] nvarchar(max) NULL,
    [WordCountTarget] int NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Books] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [Notes] (
    [Id] int NOT NULL IDENTITY,
    [EntityType] int NOT NULL,
    [EntityId] int NOT NULL,
    [Content] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Notes] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [Characters] (
    [Id] int NOT NULL IDENTITY,
    [BookId] int NOT NULL,
    [Name] nvarchar(200) NOT NULL,
    [Aliases] nvarchar(max) NULL,
    [Role] int NOT NULL,
    [Synopsis] nvarchar(max) NULL,
    [Description] nvarchar(max) NULL,
    [Arc] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Characters] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Characters_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [Locations] (
    [Id] int NOT NULL IDENTITY,
    [BookId] int NOT NULL,
    [Name] nvarchar(200) NOT NULL,
    [Description] nvarchar(max) NULL,
    [ImagePath] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Locations] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Locations_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [Parts] (
    [Id] int NOT NULL IDENTITY,
    [BookId] int NOT NULL,
    [Title] nvarchar(300) NOT NULL,
    [Synopsis] nvarchar(max) NULL,
    [SortOrder] int NOT NULL,
    [Status] int NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Parts] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Parts_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [PlotThreads] (
    [Id] int NOT NULL IDENTITY,
    [BookId] int NOT NULL,
    [Name] nvarchar(200) NOT NULL,
    [Description] nvarchar(max) NULL,
    [Color] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_PlotThreads] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_PlotThreads_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [Tags] (
    [Id] int NOT NULL IDENTITY,
    [BookId] int NOT NULL,
    [Name] nvarchar(100) NOT NULL,
    [Color] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Tags] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Tags_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [Chapters] (
    [Id] int NOT NULL IDENTITY,
    [PartId] int NULL,
    [BookId] int NOT NULL,
    [Title] nvarchar(300) NOT NULL,
    [Synopsis] nvarchar(max) NULL,
    [SortOrder] int NOT NULL,
    [WordCountTarget] int NULL,
    [Status] int NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Chapters] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Chapters_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_Chapters_Parts_PartId] FOREIGN KEY ([PartId]) REFERENCES [Parts] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [CharacterTags] (
    [CharacterId] int NOT NULL,
    [TagId] int NOT NULL,
    CONSTRAINT [PK_CharacterTags] PRIMARY KEY ([CharacterId], [TagId]),
    CONSTRAINT [FK_CharacterTags_Characters_CharacterId] FOREIGN KEY ([CharacterId]) REFERENCES [Characters] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_CharacterTags_Tags_TagId] FOREIGN KEY ([TagId]) REFERENCES [Tags] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [LocationTags] (
    [LocationId] int NOT NULL,
    [TagId] int NOT NULL,
    CONSTRAINT [PK_LocationTags] PRIMARY KEY ([LocationId], [TagId]),
    CONSTRAINT [FK_LocationTags_Locations_LocationId] FOREIGN KEY ([LocationId]) REFERENCES [Locations] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_LocationTags_Tags_TagId] FOREIGN KEY ([TagId]) REFERENCES [Tags] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [ChapterTags] (
    [ChapterId] int NOT NULL,
    [TagId] int NOT NULL,
    CONSTRAINT [PK_ChapterTags] PRIMARY KEY ([ChapterId], [TagId]),
    CONSTRAINT [FK_ChapterTags_Chapters_ChapterId] FOREIGN KEY ([ChapterId]) REFERENCES [Chapters] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_ChapterTags_Tags_TagId] FOREIGN KEY ([TagId]) REFERENCES [Tags] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [Scenes] (
    [Id] int NOT NULL IDENTITY,
    [ChapterId] int NOT NULL,
    [Title] nvarchar(300) NOT NULL,
    [Synopsis] nvarchar(max) NULL,
    [Content] nvarchar(max) NULL,
    [SortOrder] int NOT NULL,
    [WordCountTarget] int NULL,
    [PointOfView] nvarchar(max) NULL,
    [Status] int NOT NULL,
    [TimelinePosition] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Scenes] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Scenes_Chapters_ChapterId] FOREIGN KEY ([ChapterId]) REFERENCES [Chapters] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [PlotThreadScenes] (
    [PlotThreadId] int NOT NULL,
    [SceneId] int NOT NULL,
    CONSTRAINT [PK_PlotThreadScenes] PRIMARY KEY ([PlotThreadId], [SceneId]),
    CONSTRAINT [FK_PlotThreadScenes_PlotThreads_PlotThreadId] FOREIGN KEY ([PlotThreadId]) REFERENCES [PlotThreads] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_PlotThreadScenes_Scenes_SceneId] FOREIGN KEY ([SceneId]) REFERENCES [Scenes] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [SceneCharacters] (
    [SceneId] int NOT NULL,
    [CharacterId] int NOT NULL,
    CONSTRAINT [PK_SceneCharacters] PRIMARY KEY ([SceneId], [CharacterId]),
    CONSTRAINT [FK_SceneCharacters_Characters_CharacterId] FOREIGN KEY ([CharacterId]) REFERENCES [Characters] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_SceneCharacters_Scenes_SceneId] FOREIGN KEY ([SceneId]) REFERENCES [Scenes] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [SceneLocations] (
    [SceneId] int NOT NULL,
    [LocationId] int NOT NULL,
    CONSTRAINT [PK_SceneLocations] PRIMARY KEY ([SceneId], [LocationId]),
    CONSTRAINT [FK_SceneLocations_Locations_LocationId] FOREIGN KEY ([LocationId]) REFERENCES [Locations] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_SceneLocations_Scenes_SceneId] FOREIGN KEY ([SceneId]) REFERENCES [Scenes] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [SceneTags] (
    [SceneId] int NOT NULL,
    [TagId] int NOT NULL,
    CONSTRAINT [PK_SceneTags] PRIMARY KEY ([SceneId], [TagId]),
    CONSTRAINT [FK_SceneTags_Scenes_SceneId] FOREIGN KEY ([SceneId]) REFERENCES [Scenes] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_SceneTags_Tags_TagId] FOREIGN KEY ([TagId]) REFERENCES [Tags] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [Snapshots] (
    [Id] int NOT NULL IDENTITY,
    [SceneId] int NOT NULL,
    [Content] nvarchar(max) NULL,
    [Label] nvarchar(max) NULL,
    [SavedAt] datetime2 NOT NULL,
    [WordCount] int NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Snapshots] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Snapshots_Scenes_SceneId] FOREIGN KEY ([SceneId]) REFERENCES [Scenes] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [TimelineEvents] (
    [Id] int NOT NULL IDENTITY,
    [BookId] int NOT NULL,
    [Title] nvarchar(300) NOT NULL,
    [Description] nvarchar(max) NULL,
    [ChronologicalDate] nvarchar(max) NULL,
    [SortOrder] int NOT NULL,
    [LinkedSceneId] int NULL,
    [LinkedCharacterId] int NULL,
    [LinkedLocationId] int NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_TimelineEvents] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_TimelineEvents_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_TimelineEvents_Characters_LinkedCharacterId] FOREIGN KEY ([LinkedCharacterId]) REFERENCES [Characters] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TimelineEvents_Locations_LinkedLocationId] FOREIGN KEY ([LinkedLocationId]) REFERENCES [Locations] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TimelineEvents_Scenes_LinkedSceneId] FOREIGN KEY ([LinkedSceneId]) REFERENCES [Scenes] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [WritingSessions] (
    [Id] int NOT NULL IDENTITY,
    [SceneId] int NOT NULL,
    [Date] date NOT NULL,
    [WordsWritten] int NOT NULL,
    [WordCountAtEnd] int NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_WritingSessions] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_WritingSessions_Scenes_SceneId] FOREIGN KEY ([SceneId]) REFERENCES [Scenes] ([Id]) ON DELETE CASCADE
);
GO

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'CoverImagePath', N'CreatedAt', N'Description', N'Genre', N'Subtitle', N'Title', N'UpdatedAt', N'WordCountTarget') AND [object_id] = OBJECT_ID(N'[Books]'))
    SET IDENTITY_INSERT [Books] ON;
INSERT INTO [Books] ([Id], [CoverImagePath], [CreatedAt], [Description], [Genre], [Subtitle], [Title], [UpdatedAt], [WordCountTarget])
VALUES (1, NULL, '2024-01-01T00:00:00.0000000Z', N'This sample Book was created on first run. Edit or delete it to begin your own manuscript.', N'Fantasy', N'A Chronicle sample project', N'My First Book', '2024-01-01T00:00:00.0000000Z', 80000);
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'CoverImagePath', N'CreatedAt', N'Description', N'Genre', N'Subtitle', N'Title', N'UpdatedAt', N'WordCountTarget') AND [object_id] = OBJECT_ID(N'[Books]'))
    SET IDENTITY_INSERT [Books] OFF;
GO

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'BookId', N'CreatedAt', N'SortOrder', N'Status', N'Synopsis', N'Title', N'UpdatedAt') AND [object_id] = OBJECT_ID(N'[Parts]'))
    SET IDENTITY_INSERT [Parts] ON;
INSERT INTO [Parts] ([Id], [BookId], [CreatedAt], [SortOrder], [Status], [Synopsis], [Title], [UpdatedAt])
VALUES (1, 1, '2024-01-01T00:00:00.0000000Z', 0, 0, N'The opening movement of the story.', N'Part One', '2024-01-01T00:00:00.0000000Z');
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'BookId', N'CreatedAt', N'SortOrder', N'Status', N'Synopsis', N'Title', N'UpdatedAt') AND [object_id] = OBJECT_ID(N'[Parts]'))
    SET IDENTITY_INSERT [Parts] OFF;
GO

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'BookId', N'CreatedAt', N'PartId', N'SortOrder', N'Status', N'Synopsis', N'Title', N'UpdatedAt', N'WordCountTarget') AND [object_id] = OBJECT_ID(N'[Chapters]'))
    SET IDENTITY_INSERT [Chapters] ON;
INSERT INTO [Chapters] ([Id], [BookId], [CreatedAt], [PartId], [SortOrder], [Status], [Synopsis], [Title], [UpdatedAt], [WordCountTarget])
VALUES (1, 1, '2024-01-01T00:00:00.0000000Z', 1, 0, 0, N'Where it all begins.', N'Chapter One', '2024-01-01T00:00:00.0000000Z', NULL);
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'BookId', N'CreatedAt', N'PartId', N'SortOrder', N'Status', N'Synopsis', N'Title', N'UpdatedAt', N'WordCountTarget') AND [object_id] = OBJECT_ID(N'[Chapters]'))
    SET IDENTITY_INSERT [Chapters] OFF;
GO

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'ChapterId', N'Content', N'CreatedAt', N'PointOfView', N'SortOrder', N'Status', N'Synopsis', N'TimelinePosition', N'Title', N'UpdatedAt', N'WordCountTarget') AND [object_id] = OBJECT_ID(N'[Scenes]'))
    SET IDENTITY_INSERT [Scenes] ON;
INSERT INTO [Scenes] ([Id], [ChapterId], [Content], [CreatedAt], [PointOfView], [SortOrder], [Status], [Synopsis], [TimelinePosition], [Title], [UpdatedAt], [WordCountTarget])
VALUES (1, 1, CONCAT(CAST(N'# Opening Scene' AS nvarchar(max)), nchar(10), nchar(10), N'Start writing here...'), '2024-01-01T00:00:00.0000000Z', NULL, 0, 0, N'The very first index card.', NULL, N'Opening Scene', '2024-01-01T00:00:00.0000000Z', NULL);
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'ChapterId', N'Content', N'CreatedAt', N'PointOfView', N'SortOrder', N'Status', N'Synopsis', N'TimelinePosition', N'Title', N'UpdatedAt', N'WordCountTarget') AND [object_id] = OBJECT_ID(N'[Scenes]'))
    SET IDENTITY_INSERT [Scenes] OFF;
GO

CREATE INDEX [IX_Books_Title] ON [Books] ([Title]);
GO

CREATE INDEX [IX_Chapters_BookId_SortOrder] ON [Chapters] ([BookId], [SortOrder]);
GO

CREATE INDEX [IX_Chapters_PartId] ON [Chapters] ([PartId]);
GO

CREATE INDEX [IX_ChapterTags_TagId] ON [ChapterTags] ([TagId]);
GO

CREATE INDEX [IX_Characters_BookId_Name] ON [Characters] ([BookId], [Name]);
GO

CREATE INDEX [IX_CharacterTags_TagId] ON [CharacterTags] ([TagId]);
GO

CREATE INDEX [IX_Locations_BookId_Name] ON [Locations] ([BookId], [Name]);
GO

CREATE INDEX [IX_LocationTags_TagId] ON [LocationTags] ([TagId]);
GO

CREATE INDEX [IX_Notes_EntityType_EntityId] ON [Notes] ([EntityType], [EntityId]);
GO

CREATE INDEX [IX_Parts_BookId_SortOrder] ON [Parts] ([BookId], [SortOrder]);
GO

CREATE INDEX [IX_PlotThreads_BookId] ON [PlotThreads] ([BookId]);
GO

CREATE INDEX [IX_PlotThreadScenes_SceneId] ON [PlotThreadScenes] ([SceneId]);
GO

CREATE INDEX [IX_SceneCharacters_CharacterId] ON [SceneCharacters] ([CharacterId]);
GO

CREATE INDEX [IX_SceneLocations_LocationId] ON [SceneLocations] ([LocationId]);
GO

CREATE INDEX [IX_Scenes_ChapterId_SortOrder] ON [Scenes] ([ChapterId], [SortOrder]);
GO

CREATE INDEX [IX_SceneTags_TagId] ON [SceneTags] ([TagId]);
GO

CREATE INDEX [IX_Snapshots_SceneId] ON [Snapshots] ([SceneId]);
GO

CREATE UNIQUE INDEX [IX_Tags_BookId_Name] ON [Tags] ([BookId], [Name]);
GO

CREATE INDEX [IX_TimelineEvents_BookId_SortOrder] ON [TimelineEvents] ([BookId], [SortOrder]);
GO

CREATE INDEX [IX_TimelineEvents_LinkedCharacterId] ON [TimelineEvents] ([LinkedCharacterId]);
GO

CREATE INDEX [IX_TimelineEvents_LinkedLocationId] ON [TimelineEvents] ([LinkedLocationId]);
GO

CREATE INDEX [IX_TimelineEvents_LinkedSceneId] ON [TimelineEvents] ([LinkedSceneId]);
GO

CREATE INDEX [IX_WritingSessions_Date] ON [WritingSessions] ([Date]);
GO

CREATE INDEX [IX_WritingSessions_SceneId_Date] ON [WritingSessions] ([SceneId], [Date]);
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20260806093115_InitialCreate', N'8.0.11');
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

-- Workspaces.CreatedByUserId and both Invitations->Users FKs are NO ACTION by design
-- (not a downgrade): Users -> WorkspaceMembers and Users -> Workspaces -> WorkspaceMembers
-- would otherwise be two cascade paths converging on WorkspaceMembers (error 1785).
CREATE TABLE [Users] (
    [Id] int NOT NULL IDENTITY,
    [Email] nvarchar(320) NULL,
    [DisplayName] nvarchar(200) NOT NULL,
    [AvatarUrl] nvarchar(500) NULL,
    [Status] int NOT NULL,
    [IsAdmin] bit NOT NULL,
    [LastLoginAt] datetime2 NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Users] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [UserLogins] (
    [Id] int NOT NULL IDENTITY,
    [UserId] int NOT NULL,
    [Provider] nvarchar(40) NOT NULL,
    [ProviderKey] nvarchar(200) NOT NULL,
    [ProviderEmail] nvarchar(320) NULL,
    [EmailVerified] bit NOT NULL,
    [LinkedAt] datetime2 NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_UserLogins] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_UserLogins_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [Workspaces] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(200) NOT NULL,
    [CreatedByUserId] int NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Workspaces] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Workspaces_Users_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO

CREATE TABLE [Invitations] (
    [Id] int NOT NULL IDENTITY,
    [Email] nvarchar(320) NOT NULL,
    [Token] nvarchar(100) NOT NULL,
    [WorkspaceId] int NULL,
    [CreatedByUserId] int NOT NULL,
    [ExpiresAt] datetime2 NOT NULL,
    [AcceptedAt] datetime2 NULL,
    [AcceptedByUserId] int NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Invitations] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Invitations_Users_AcceptedByUserId] FOREIGN KEY ([AcceptedByUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Invitations_Users_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Invitations_Workspaces_WorkspaceId] FOREIGN KEY ([WorkspaceId]) REFERENCES [Workspaces] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [WorkspaceMembers] (
    [Id] int NOT NULL IDENTITY,
    [WorkspaceId] int NOT NULL,
    [UserId] int NOT NULL,
    [Role] int NOT NULL,
    [JoinedAt] datetime2 NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_WorkspaceMembers] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_WorkspaceMembers_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_WorkspaceMembers_Workspaces_WorkspaceId] FOREIGN KEY ([WorkspaceId]) REFERENCES [Workspaces] ([Id]) ON DELETE CASCADE
);
GO

CREATE INDEX [IX_Invitations_AcceptedByUserId] ON [Invitations] ([AcceptedByUserId]);
GO

CREATE INDEX [IX_Invitations_CreatedByUserId] ON [Invitations] ([CreatedByUserId]);
GO

CREATE UNIQUE INDEX [IX_Invitations_Token] ON [Invitations] ([Token]);
GO

CREATE INDEX [IX_Invitations_WorkspaceId] ON [Invitations] ([WorkspaceId]);
GO

CREATE UNIQUE INDEX [IX_UserLogins_Provider_ProviderKey] ON [UserLogins] ([Provider], [ProviderKey]);
GO

CREATE INDEX [IX_UserLogins_UserId] ON [UserLogins] ([UserId]);
GO

CREATE UNIQUE INDEX [IX_Users_Email] ON [Users] ([Email]) WHERE [Email] IS NOT NULL;
GO

CREATE INDEX [IX_WorkspaceMembers_UserId] ON [WorkspaceMembers] ([UserId]);
GO

CREATE UNIQUE INDEX [IX_WorkspaceMembers_WorkspaceId_UserId] ON [WorkspaceMembers] ([WorkspaceId], [UserId]);
GO

CREATE INDEX [IX_Workspaces_CreatedByUserId] ON [Workspaces] ([CreatedByUserId]);
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20260903164338_AddIdentityAndWorkspace', N'8.0.11');
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

ALTER TABLE [WritingSessions] ADD [WorkspaceId] int NOT NULL DEFAULT 0;
GO

ALTER TABLE [TimelineEvents] ADD [WorkspaceId] int NOT NULL DEFAULT 0;
GO

ALTER TABLE [Tags] ADD [WorkspaceId] int NOT NULL DEFAULT 0;
GO

ALTER TABLE [Snapshots] ADD [WorkspaceId] int NOT NULL DEFAULT 0;
GO

ALTER TABLE [SceneTags] ADD [WorkspaceId] int NOT NULL DEFAULT 0;
GO

ALTER TABLE [Scenes] ADD [WorkspaceId] int NOT NULL DEFAULT 0;
GO

ALTER TABLE [SceneLocations] ADD [WorkspaceId] int NOT NULL DEFAULT 0;
GO

ALTER TABLE [SceneCharacters] ADD [WorkspaceId] int NOT NULL DEFAULT 0;
GO

ALTER TABLE [PlotThreadScenes] ADD [WorkspaceId] int NOT NULL DEFAULT 0;
GO

ALTER TABLE [PlotThreads] ADD [WorkspaceId] int NOT NULL DEFAULT 0;
GO

ALTER TABLE [Parts] ADD [WorkspaceId] int NOT NULL DEFAULT 0;
GO

ALTER TABLE [Notes] ADD [WorkspaceId] int NOT NULL DEFAULT 0;
GO

ALTER TABLE [LocationTags] ADD [WorkspaceId] int NOT NULL DEFAULT 0;
GO

ALTER TABLE [Locations] ADD [WorkspaceId] int NOT NULL DEFAULT 0;
GO

ALTER TABLE [CharacterTags] ADD [WorkspaceId] int NOT NULL DEFAULT 0;
GO

ALTER TABLE [Characters] ADD [WorkspaceId] int NOT NULL DEFAULT 0;
GO

ALTER TABLE [ChapterTags] ADD [WorkspaceId] int NOT NULL DEFAULT 0;
GO

ALTER TABLE [Chapters] ADD [WorkspaceId] int NOT NULL DEFAULT 0;
GO

ALTER TABLE [Books] ADD [WorkspaceId] int NOT NULL DEFAULT 0;
GO

UPDATE [Books] SET [WorkspaceId] = 0
WHERE [Id] = 1;
SELECT @@ROWCOUNT;

GO

UPDATE [Chapters] SET [WorkspaceId] = 0
WHERE [Id] = 1;
SELECT @@ROWCOUNT;

GO

UPDATE [Parts] SET [WorkspaceId] = 0
WHERE [Id] = 1;
SELECT @@ROWCOUNT;

GO

UPDATE [Scenes] SET [WorkspaceId] = 0
WHERE [Id] = 1;
SELECT @@ROWCOUNT;

GO

CREATE INDEX [IX_WritingSessions_WorkspaceId] ON [WritingSessions] ([WorkspaceId]);
GO

CREATE INDEX [IX_Snapshots_WorkspaceId] ON [Snapshots] ([WorkspaceId]);
GO

CREATE INDEX [IX_Scenes_WorkspaceId] ON [Scenes] ([WorkspaceId]);
GO

CREATE INDEX [IX_Notes_WorkspaceId] ON [Notes] ([WorkspaceId]);
GO

CREATE INDEX [IX_Chapters_WorkspaceId] ON [Chapters] ([WorkspaceId]);
GO

CREATE INDEX [IX_Books_WorkspaceId] ON [Books] ([WorkspaceId]);
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20260903172110_AddWorkspaceScoping', N'8.0.11');
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

DELETE FROM [Scenes]
WHERE [Id] = 1;
SELECT @@ROWCOUNT;

GO

DELETE FROM [Chapters]
WHERE [Id] = 1;
SELECT @@ROWCOUNT;

GO

DELETE FROM [Parts]
WHERE [Id] = 1;
SELECT @@ROWCOUNT;

GO

DELETE FROM [Books]
WHERE [Id] = 1;
SELECT @@ROWCOUNT;

GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20260903175327_RemoveDemoSeed', N'8.0.11');
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

CREATE TABLE [DataProtectionKeys] (
    [Id] int NOT NULL IDENTITY,
    [FriendlyName] nvarchar(max) NULL,
    [Xml] nvarchar(max) NULL,
    CONSTRAINT [PK_DataProtectionKeys] PRIMARY KEY ([Id])
);
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20260903194722_AddDataProtectionKeys', N'8.0.11');
GO

COMMIT;
GO

