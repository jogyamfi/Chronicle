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

