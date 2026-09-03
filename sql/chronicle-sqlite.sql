-- ============================================================================
-- Chronicle - SQLite schema
-- Generated from the Chronicle.Migrations.Sqlite migrations (EF Core 8),
-- including the FTS5 "fts_scenes" virtual table + sync triggers used for
-- full-text search.
--
-- Cascade note: SQLite permits multiple ON DELETE CASCADE paths to the same
-- table, so the model's cascade deletes are kept as-is (deleting any parent
-- removes its dependents). No NO ACTION downgrades are required here, unlike the
-- SQL Server script. Enable enforcement per connection with `PRAGMA foreign_keys = ON;`.
-- ============================================================================

CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" TEXT NOT NULL CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY,
    "ProductVersion" TEXT NOT NULL
);

BEGIN TRANSACTION;

CREATE TABLE "Books" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Books" PRIMARY KEY AUTOINCREMENT,
    "Title" TEXT NOT NULL,
    "Subtitle" TEXT NULL,
    "Description" TEXT NULL,
    "CoverImagePath" TEXT NULL,
    "Genre" TEXT NULL,
    "WordCountTarget" INTEGER NULL,
    "CreatedAt" TEXT NOT NULL,
    "UpdatedAt" TEXT NOT NULL
);

CREATE TABLE "Notes" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Notes" PRIMARY KEY AUTOINCREMENT,
    "EntityType" INTEGER NOT NULL,
    "EntityId" INTEGER NOT NULL,
    "Content" TEXT NULL,
    "CreatedAt" TEXT NOT NULL,
    "UpdatedAt" TEXT NOT NULL
);

CREATE TABLE "Characters" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Characters" PRIMARY KEY AUTOINCREMENT,
    "BookId" INTEGER NOT NULL,
    "Name" TEXT NOT NULL,
    "Aliases" TEXT NULL,
    "Role" INTEGER NOT NULL,
    "Synopsis" TEXT NULL,
    "Description" TEXT NULL,
    "Arc" TEXT NULL,
    "CreatedAt" TEXT NOT NULL,
    "UpdatedAt" TEXT NOT NULL,
    CONSTRAINT "FK_Characters_Books_BookId" FOREIGN KEY ("BookId") REFERENCES "Books" ("Id") ON DELETE CASCADE
);

CREATE TABLE "Locations" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Locations" PRIMARY KEY AUTOINCREMENT,
    "BookId" INTEGER NOT NULL,
    "Name" TEXT NOT NULL,
    "Description" TEXT NULL,
    "ImagePath" TEXT NULL,
    "CreatedAt" TEXT NOT NULL,
    "UpdatedAt" TEXT NOT NULL,
    CONSTRAINT "FK_Locations_Books_BookId" FOREIGN KEY ("BookId") REFERENCES "Books" ("Id") ON DELETE CASCADE
);

CREATE TABLE "Parts" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Parts" PRIMARY KEY AUTOINCREMENT,
    "BookId" INTEGER NOT NULL,
    "Title" TEXT NOT NULL,
    "Synopsis" TEXT NULL,
    "SortOrder" INTEGER NOT NULL,
    "Status" INTEGER NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    "UpdatedAt" TEXT NOT NULL,
    CONSTRAINT "FK_Parts_Books_BookId" FOREIGN KEY ("BookId") REFERENCES "Books" ("Id") ON DELETE CASCADE
);

CREATE TABLE "PlotThreads" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_PlotThreads" PRIMARY KEY AUTOINCREMENT,
    "BookId" INTEGER NOT NULL,
    "Name" TEXT NOT NULL,
    "Description" TEXT NULL,
    "Color" TEXT NULL,
    "CreatedAt" TEXT NOT NULL,
    "UpdatedAt" TEXT NOT NULL,
    CONSTRAINT "FK_PlotThreads_Books_BookId" FOREIGN KEY ("BookId") REFERENCES "Books" ("Id") ON DELETE CASCADE
);

CREATE TABLE "Tags" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Tags" PRIMARY KEY AUTOINCREMENT,
    "BookId" INTEGER NOT NULL,
    "Name" TEXT NOT NULL,
    "Color" TEXT NULL,
    "CreatedAt" TEXT NOT NULL,
    "UpdatedAt" TEXT NOT NULL,
    CONSTRAINT "FK_Tags_Books_BookId" FOREIGN KEY ("BookId") REFERENCES "Books" ("Id") ON DELETE CASCADE
);

CREATE TABLE "Chapters" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Chapters" PRIMARY KEY AUTOINCREMENT,
    "PartId" INTEGER NULL,
    "BookId" INTEGER NOT NULL,
    "Title" TEXT NOT NULL,
    "Synopsis" TEXT NULL,
    "SortOrder" INTEGER NOT NULL,
    "WordCountTarget" INTEGER NULL,
    "Status" INTEGER NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    "UpdatedAt" TEXT NOT NULL,
    CONSTRAINT "FK_Chapters_Books_BookId" FOREIGN KEY ("BookId") REFERENCES "Books" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_Chapters_Parts_PartId" FOREIGN KEY ("PartId") REFERENCES "Parts" ("Id") ON DELETE CASCADE
);

CREATE TABLE "CharacterTags" (
    "CharacterId" INTEGER NOT NULL,
    "TagId" INTEGER NOT NULL,
    CONSTRAINT "PK_CharacterTags" PRIMARY KEY ("CharacterId", "TagId"),
    CONSTRAINT "FK_CharacterTags_Characters_CharacterId" FOREIGN KEY ("CharacterId") REFERENCES "Characters" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_CharacterTags_Tags_TagId" FOREIGN KEY ("TagId") REFERENCES "Tags" ("Id") ON DELETE CASCADE
);

CREATE TABLE "LocationTags" (
    "LocationId" INTEGER NOT NULL,
    "TagId" INTEGER NOT NULL,
    CONSTRAINT "PK_LocationTags" PRIMARY KEY ("LocationId", "TagId"),
    CONSTRAINT "FK_LocationTags_Locations_LocationId" FOREIGN KEY ("LocationId") REFERENCES "Locations" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_LocationTags_Tags_TagId" FOREIGN KEY ("TagId") REFERENCES "Tags" ("Id") ON DELETE CASCADE
);

CREATE TABLE "ChapterTags" (
    "ChapterId" INTEGER NOT NULL,
    "TagId" INTEGER NOT NULL,
    CONSTRAINT "PK_ChapterTags" PRIMARY KEY ("ChapterId", "TagId"),
    CONSTRAINT "FK_ChapterTags_Chapters_ChapterId" FOREIGN KEY ("ChapterId") REFERENCES "Chapters" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_ChapterTags_Tags_TagId" FOREIGN KEY ("TagId") REFERENCES "Tags" ("Id") ON DELETE CASCADE
);

CREATE TABLE "Scenes" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Scenes" PRIMARY KEY AUTOINCREMENT,
    "ChapterId" INTEGER NOT NULL,
    "Title" TEXT NOT NULL,
    "Synopsis" TEXT NULL,
    "Content" TEXT NULL,
    "SortOrder" INTEGER NOT NULL,
    "WordCountTarget" INTEGER NULL,
    "PointOfView" TEXT NULL,
    "Status" INTEGER NOT NULL,
    "TimelinePosition" TEXT NULL,
    "CreatedAt" TEXT NOT NULL,
    "UpdatedAt" TEXT NOT NULL,
    CONSTRAINT "FK_Scenes_Chapters_ChapterId" FOREIGN KEY ("ChapterId") REFERENCES "Chapters" ("Id") ON DELETE CASCADE
);

CREATE TABLE "PlotThreadScenes" (
    "PlotThreadId" INTEGER NOT NULL,
    "SceneId" INTEGER NOT NULL,
    CONSTRAINT "PK_PlotThreadScenes" PRIMARY KEY ("PlotThreadId", "SceneId"),
    CONSTRAINT "FK_PlotThreadScenes_PlotThreads_PlotThreadId" FOREIGN KEY ("PlotThreadId") REFERENCES "PlotThreads" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_PlotThreadScenes_Scenes_SceneId" FOREIGN KEY ("SceneId") REFERENCES "Scenes" ("Id") ON DELETE CASCADE
);

CREATE TABLE "SceneCharacters" (
    "SceneId" INTEGER NOT NULL,
    "CharacterId" INTEGER NOT NULL,
    CONSTRAINT "PK_SceneCharacters" PRIMARY KEY ("SceneId", "CharacterId"),
    CONSTRAINT "FK_SceneCharacters_Characters_CharacterId" FOREIGN KEY ("CharacterId") REFERENCES "Characters" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_SceneCharacters_Scenes_SceneId" FOREIGN KEY ("SceneId") REFERENCES "Scenes" ("Id") ON DELETE CASCADE
);

CREATE TABLE "SceneLocations" (
    "SceneId" INTEGER NOT NULL,
    "LocationId" INTEGER NOT NULL,
    CONSTRAINT "PK_SceneLocations" PRIMARY KEY ("SceneId", "LocationId"),
    CONSTRAINT "FK_SceneLocations_Locations_LocationId" FOREIGN KEY ("LocationId") REFERENCES "Locations" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_SceneLocations_Scenes_SceneId" FOREIGN KEY ("SceneId") REFERENCES "Scenes" ("Id") ON DELETE CASCADE
);

CREATE TABLE "SceneTags" (
    "SceneId" INTEGER NOT NULL,
    "TagId" INTEGER NOT NULL,
    CONSTRAINT "PK_SceneTags" PRIMARY KEY ("SceneId", "TagId"),
    CONSTRAINT "FK_SceneTags_Scenes_SceneId" FOREIGN KEY ("SceneId") REFERENCES "Scenes" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_SceneTags_Tags_TagId" FOREIGN KEY ("TagId") REFERENCES "Tags" ("Id") ON DELETE CASCADE
);

CREATE TABLE "Snapshots" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Snapshots" PRIMARY KEY AUTOINCREMENT,
    "SceneId" INTEGER NOT NULL,
    "Content" TEXT NULL,
    "Label" TEXT NULL,
    "SavedAt" TEXT NOT NULL,
    "WordCount" INTEGER NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    "UpdatedAt" TEXT NOT NULL,
    CONSTRAINT "FK_Snapshots_Scenes_SceneId" FOREIGN KEY ("SceneId") REFERENCES "Scenes" ("Id") ON DELETE CASCADE
);

CREATE TABLE "TimelineEvents" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_TimelineEvents" PRIMARY KEY AUTOINCREMENT,
    "BookId" INTEGER NOT NULL,
    "Title" TEXT NOT NULL,
    "Description" TEXT NULL,
    "ChronologicalDate" TEXT NULL,
    "SortOrder" INTEGER NOT NULL,
    "LinkedSceneId" INTEGER NULL,
    "LinkedCharacterId" INTEGER NULL,
    "LinkedLocationId" INTEGER NULL,
    "CreatedAt" TEXT NOT NULL,
    "UpdatedAt" TEXT NOT NULL,
    CONSTRAINT "FK_TimelineEvents_Books_BookId" FOREIGN KEY ("BookId") REFERENCES "Books" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_TimelineEvents_Characters_LinkedCharacterId" FOREIGN KEY ("LinkedCharacterId") REFERENCES "Characters" ("Id") ON DELETE SET NULL,
    CONSTRAINT "FK_TimelineEvents_Locations_LinkedLocationId" FOREIGN KEY ("LinkedLocationId") REFERENCES "Locations" ("Id") ON DELETE SET NULL,
    CONSTRAINT "FK_TimelineEvents_Scenes_LinkedSceneId" FOREIGN KEY ("LinkedSceneId") REFERENCES "Scenes" ("Id") ON DELETE SET NULL
);

CREATE TABLE "WritingSessions" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_WritingSessions" PRIMARY KEY AUTOINCREMENT,
    "SceneId" INTEGER NOT NULL,
    "Date" TEXT NOT NULL,
    "WordsWritten" INTEGER NOT NULL,
    "WordCountAtEnd" INTEGER NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    "UpdatedAt" TEXT NOT NULL,
    CONSTRAINT "FK_WritingSessions_Scenes_SceneId" FOREIGN KEY ("SceneId") REFERENCES "Scenes" ("Id") ON DELETE CASCADE
);

INSERT INTO "Books" ("Id", "CoverImagePath", "CreatedAt", "Description", "Genre", "Subtitle", "Title", "UpdatedAt", "WordCountTarget")
VALUES (1, NULL, '2024-01-01 00:00:00', 'This sample Book was created on first run. Edit or delete it to begin your own manuscript.', 'Fantasy', 'A Chronicle sample project', 'My First Book', '2024-01-01 00:00:00', 80000);
SELECT changes();


INSERT INTO "Parts" ("Id", "BookId", "CreatedAt", "SortOrder", "Status", "Synopsis", "Title", "UpdatedAt")
VALUES (1, 1, '2024-01-01 00:00:00', 0, 0, 'The opening movement of the story.', 'Part One', '2024-01-01 00:00:00');
SELECT changes();


INSERT INTO "Chapters" ("Id", "BookId", "CreatedAt", "PartId", "SortOrder", "Status", "Synopsis", "Title", "UpdatedAt", "WordCountTarget")
VALUES (1, 1, '2024-01-01 00:00:00', 1, 0, 0, 'Where it all begins.', 'Chapter One', '2024-01-01 00:00:00', NULL);
SELECT changes();


INSERT INTO "Scenes" ("Id", "ChapterId", "Content", "CreatedAt", "PointOfView", "SortOrder", "Status", "Synopsis", "TimelinePosition", "Title", "UpdatedAt", "WordCountTarget")
VALUES (1, 1, (('# Opening Scene' || CHAR(10)) || (CHAR(10) || 'Start writing here...')), '2024-01-01 00:00:00', NULL, 0, 0, 'The very first index card.', NULL, 'Opening Scene', '2024-01-01 00:00:00', NULL);
SELECT changes();


CREATE INDEX "IX_Books_Title" ON "Books" ("Title");

CREATE INDEX "IX_Chapters_BookId_SortOrder" ON "Chapters" ("BookId", "SortOrder");

CREATE INDEX "IX_Chapters_PartId" ON "Chapters" ("PartId");

CREATE INDEX "IX_ChapterTags_TagId" ON "ChapterTags" ("TagId");

CREATE INDEX "IX_Characters_BookId_Name" ON "Characters" ("BookId", "Name");

CREATE INDEX "IX_CharacterTags_TagId" ON "CharacterTags" ("TagId");

CREATE INDEX "IX_Locations_BookId_Name" ON "Locations" ("BookId", "Name");

CREATE INDEX "IX_LocationTags_TagId" ON "LocationTags" ("TagId");

CREATE INDEX "IX_Notes_EntityType_EntityId" ON "Notes" ("EntityType", "EntityId");

CREATE INDEX "IX_Parts_BookId_SortOrder" ON "Parts" ("BookId", "SortOrder");

CREATE INDEX "IX_PlotThreads_BookId" ON "PlotThreads" ("BookId");

CREATE INDEX "IX_PlotThreadScenes_SceneId" ON "PlotThreadScenes" ("SceneId");

CREATE INDEX "IX_SceneCharacters_CharacterId" ON "SceneCharacters" ("CharacterId");

CREATE INDEX "IX_SceneLocations_LocationId" ON "SceneLocations" ("LocationId");

CREATE INDEX "IX_Scenes_ChapterId_SortOrder" ON "Scenes" ("ChapterId", "SortOrder");

CREATE INDEX "IX_SceneTags_TagId" ON "SceneTags" ("TagId");

CREATE INDEX "IX_Snapshots_SceneId" ON "Snapshots" ("SceneId");

CREATE UNIQUE INDEX "IX_Tags_BookId_Name" ON "Tags" ("BookId", "Name");

CREATE INDEX "IX_TimelineEvents_BookId_SortOrder" ON "TimelineEvents" ("BookId", "SortOrder");

CREATE INDEX "IX_TimelineEvents_LinkedCharacterId" ON "TimelineEvents" ("LinkedCharacterId");

CREATE INDEX "IX_TimelineEvents_LinkedLocationId" ON "TimelineEvents" ("LinkedLocationId");

CREATE INDEX "IX_TimelineEvents_LinkedSceneId" ON "TimelineEvents" ("LinkedSceneId");

CREATE INDEX "IX_WritingSessions_Date" ON "WritingSessions" ("Date");

CREATE INDEX "IX_WritingSessions_SceneId_Date" ON "WritingSessions" ("SceneId", "Date");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260805203649_InitialCreate', '8.0.11');

COMMIT;

BEGIN TRANSACTION;


CREATE VIRTUAL TABLE fts_scenes USING fts5(
    Title,
    Synopsis,
    Content,
    content='Scenes',
    content_rowid='Id'
);


CREATE TRIGGER scenes_ai AFTER INSERT ON Scenes BEGIN
    INSERT INTO fts_scenes(rowid, Title, Synopsis, Content)
    VALUES (new.Id, new.Title, new.Synopsis, new.Content);
END;


CREATE TRIGGER scenes_ad AFTER DELETE ON Scenes BEGIN
    INSERT INTO fts_scenes(fts_scenes, rowid, Title, Synopsis, Content)
    VALUES ('delete', old.Id, old.Title, old.Synopsis, old.Content);
END;


CREATE TRIGGER scenes_au AFTER UPDATE ON Scenes BEGIN
    INSERT INTO fts_scenes(fts_scenes, rowid, Title, Synopsis, Content)
    VALUES ('delete', old.Id, old.Title, old.Synopsis, old.Content);
    INSERT INTO fts_scenes(rowid, Title, Synopsis, Content)
    VALUES (new.Id, new.Title, new.Synopsis, new.Content);
END;


INSERT INTO fts_scenes(rowid, Title, Synopsis, Content)
SELECT Id, Title, Synopsis, Content FROM Scenes;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260805220329_AddSceneFtsSearch', '8.0.11');

COMMIT;

BEGIN TRANSACTION;

CREATE TABLE "Users" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Users" PRIMARY KEY AUTOINCREMENT,
    "Email" TEXT NULL,
    "DisplayName" TEXT NOT NULL,
    "AvatarUrl" TEXT NULL,
    "Status" INTEGER NOT NULL,
    "IsAdmin" INTEGER NOT NULL,
    "LastLoginAt" TEXT NULL,
    "CreatedAt" TEXT NOT NULL,
    "UpdatedAt" TEXT NOT NULL
);

CREATE TABLE "UserLogins" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_UserLogins" PRIMARY KEY AUTOINCREMENT,
    "UserId" INTEGER NOT NULL,
    "Provider" TEXT NOT NULL,
    "ProviderKey" TEXT NOT NULL,
    "ProviderEmail" TEXT NULL,
    "EmailVerified" INTEGER NOT NULL,
    "LinkedAt" TEXT NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    "UpdatedAt" TEXT NOT NULL,
    CONSTRAINT "FK_UserLogins_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
);

CREATE TABLE "Workspaces" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Workspaces" PRIMARY KEY AUTOINCREMENT,
    "Name" TEXT NOT NULL,
    "CreatedByUserId" INTEGER NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    "UpdatedAt" TEXT NOT NULL,
    CONSTRAINT "FK_Workspaces_Users_CreatedByUserId" FOREIGN KEY ("CreatedByUserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "Invitations" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Invitations" PRIMARY KEY AUTOINCREMENT,
    "Email" TEXT NOT NULL,
    "Token" TEXT NOT NULL,
    "WorkspaceId" INTEGER NULL,
    "CreatedByUserId" INTEGER NOT NULL,
    "ExpiresAt" TEXT NOT NULL,
    "AcceptedAt" TEXT NULL,
    "AcceptedByUserId" INTEGER NULL,
    "CreatedAt" TEXT NOT NULL,
    "UpdatedAt" TEXT NOT NULL,
    CONSTRAINT "FK_Invitations_Users_AcceptedByUserId" FOREIGN KEY ("AcceptedByUserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Invitations_Users_CreatedByUserId" FOREIGN KEY ("CreatedByUserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Invitations_Workspaces_WorkspaceId" FOREIGN KEY ("WorkspaceId") REFERENCES "Workspaces" ("Id") ON DELETE CASCADE
);

CREATE TABLE "WorkspaceMembers" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_WorkspaceMembers" PRIMARY KEY AUTOINCREMENT,
    "WorkspaceId" INTEGER NOT NULL,
    "UserId" INTEGER NOT NULL,
    "Role" INTEGER NOT NULL,
    "JoinedAt" TEXT NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    "UpdatedAt" TEXT NOT NULL,
    CONSTRAINT "FK_WorkspaceMembers_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_WorkspaceMembers_Workspaces_WorkspaceId" FOREIGN KEY ("WorkspaceId") REFERENCES "Workspaces" ("Id") ON DELETE CASCADE
);

CREATE INDEX "IX_Invitations_AcceptedByUserId" ON "Invitations" ("AcceptedByUserId");

CREATE INDEX "IX_Invitations_CreatedByUserId" ON "Invitations" ("CreatedByUserId");

CREATE UNIQUE INDEX "IX_Invitations_Token" ON "Invitations" ("Token");

CREATE INDEX "IX_Invitations_WorkspaceId" ON "Invitations" ("WorkspaceId");

CREATE UNIQUE INDEX "IX_UserLogins_Provider_ProviderKey" ON "UserLogins" ("Provider", "ProviderKey");

CREATE INDEX "IX_UserLogins_UserId" ON "UserLogins" ("UserId");

CREATE UNIQUE INDEX "IX_Users_Email" ON "Users" ("Email") WHERE "Email" IS NOT NULL;

CREATE INDEX "IX_WorkspaceMembers_UserId" ON "WorkspaceMembers" ("UserId");

CREATE UNIQUE INDEX "IX_WorkspaceMembers_WorkspaceId_UserId" ON "WorkspaceMembers" ("WorkspaceId", "UserId");

CREATE INDEX "IX_Workspaces_CreatedByUserId" ON "Workspaces" ("CreatedByUserId");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260903164318_AddIdentityAndWorkspace', '8.0.11');

COMMIT;

BEGIN TRANSACTION;

ALTER TABLE "WritingSessions" ADD "WorkspaceId" INTEGER NOT NULL DEFAULT 0;

ALTER TABLE "TimelineEvents" ADD "WorkspaceId" INTEGER NOT NULL DEFAULT 0;

ALTER TABLE "Tags" ADD "WorkspaceId" INTEGER NOT NULL DEFAULT 0;

ALTER TABLE "Snapshots" ADD "WorkspaceId" INTEGER NOT NULL DEFAULT 0;

ALTER TABLE "SceneTags" ADD "WorkspaceId" INTEGER NOT NULL DEFAULT 0;

ALTER TABLE "Scenes" ADD "WorkspaceId" INTEGER NOT NULL DEFAULT 0;

ALTER TABLE "SceneLocations" ADD "WorkspaceId" INTEGER NOT NULL DEFAULT 0;

ALTER TABLE "SceneCharacters" ADD "WorkspaceId" INTEGER NOT NULL DEFAULT 0;

ALTER TABLE "PlotThreadScenes" ADD "WorkspaceId" INTEGER NOT NULL DEFAULT 0;

ALTER TABLE "PlotThreads" ADD "WorkspaceId" INTEGER NOT NULL DEFAULT 0;

ALTER TABLE "Parts" ADD "WorkspaceId" INTEGER NOT NULL DEFAULT 0;

ALTER TABLE "Notes" ADD "WorkspaceId" INTEGER NOT NULL DEFAULT 0;

ALTER TABLE "LocationTags" ADD "WorkspaceId" INTEGER NOT NULL DEFAULT 0;

ALTER TABLE "Locations" ADD "WorkspaceId" INTEGER NOT NULL DEFAULT 0;

ALTER TABLE "CharacterTags" ADD "WorkspaceId" INTEGER NOT NULL DEFAULT 0;

ALTER TABLE "Characters" ADD "WorkspaceId" INTEGER NOT NULL DEFAULT 0;

ALTER TABLE "ChapterTags" ADD "WorkspaceId" INTEGER NOT NULL DEFAULT 0;

ALTER TABLE "Chapters" ADD "WorkspaceId" INTEGER NOT NULL DEFAULT 0;

ALTER TABLE "Books" ADD "WorkspaceId" INTEGER NOT NULL DEFAULT 0;

UPDATE "Books" SET "WorkspaceId" = 0
WHERE "Id" = 1;
SELECT changes();


UPDATE "Chapters" SET "WorkspaceId" = 0
WHERE "Id" = 1;
SELECT changes();


UPDATE "Parts" SET "WorkspaceId" = 0
WHERE "Id" = 1;
SELECT changes();


UPDATE "Scenes" SET "WorkspaceId" = 0
WHERE "Id" = 1;
SELECT changes();


CREATE INDEX "IX_WritingSessions_WorkspaceId" ON "WritingSessions" ("WorkspaceId");

CREATE INDEX "IX_Snapshots_WorkspaceId" ON "Snapshots" ("WorkspaceId");

CREATE INDEX "IX_Scenes_WorkspaceId" ON "Scenes" ("WorkspaceId");

CREATE INDEX "IX_Notes_WorkspaceId" ON "Notes" ("WorkspaceId");

CREATE INDEX "IX_Chapters_WorkspaceId" ON "Chapters" ("WorkspaceId");

CREATE INDEX "IX_Books_WorkspaceId" ON "Books" ("WorkspaceId");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260903172050_AddWorkspaceScoping', '8.0.11');

COMMIT;

BEGIN TRANSACTION;

DELETE FROM "Scenes"
WHERE "Id" = 1;
SELECT changes();


DELETE FROM "Chapters"
WHERE "Id" = 1;
SELECT changes();


DELETE FROM "Parts"
WHERE "Id" = 1;
SELECT changes();


DELETE FROM "Books"
WHERE "Id" = 1;
SELECT changes();


INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260903175308_RemoveDemoSeed', '8.0.11');

COMMIT;

BEGIN TRANSACTION;

CREATE TABLE "DataProtectionKeys" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_DataProtectionKeys" PRIMARY KEY AUTOINCREMENT,
    "FriendlyName" TEXT NULL,
    "Xml" TEXT NULL
);

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260903194704_AddDataProtectionKeys', '8.0.11');

COMMIT;


