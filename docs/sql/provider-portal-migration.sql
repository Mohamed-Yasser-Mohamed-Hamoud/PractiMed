/*
  PractiMed Phase 3 (provider portal) - additive schema change.
  Safe to run more than once: every statement is guarded, nothing is dropped,
  no existing row is modified except to fill a column that was just added.
  Run against PractiMedDb in the hosting panel before deploying the new build.
*/

SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;
GO

/* 1. Users.SecurityStamp - lets a password change or a deactivation invalidate open cookies. */
IF COL_LENGTH('dbo.Users', 'SecurityStamp') IS NULL
BEGIN
    ALTER TABLE [dbo].[Users] ADD [SecurityStamp] nvarchar(64) NULL;
END
GO

UPDATE [dbo].[Users]
SET [SecurityStamp] = LOWER(REPLACE(CONVERT(nvarchar(36), NEWID()), '-', ''))
WHERE [SecurityStamp] IS NULL;
GO

/* 2. Record the EF migration so the model snapshot and the database agree. */
IF OBJECT_ID('dbo.__EFMigrationsHistory') IS NULL
BEGIN
    CREATE TABLE [dbo].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM [dbo].[__EFMigrationsHistory] WHERE [MigrationId] = N'20261209083933_AddProviderPortalAuth')
BEGIN
    INSERT INTO [dbo].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209083933_AddProviderPortalAuth', N'10.0.16');
END
GO

/* 3. FacilitySpecialties: the specialties a facility declares in its profile. Additive, idempotent. */
IF OBJECT_ID('dbo.FacilitySpecialties') IS NULL
BEGIN
    CREATE TABLE [dbo].[FacilitySpecialties] (
        [FacilityId] int NOT NULL,
        [SpecialtyId] int NOT NULL,
        CONSTRAINT [PK_FacilitySpecialties] PRIMARY KEY ([FacilityId], [SpecialtyId]),
        CONSTRAINT [FK_FacilitySpecialties_Facilities_FacilityId] FOREIGN KEY ([FacilityId]) REFERENCES [dbo].[Facilities] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_FacilitySpecialties_Specialties_SpecialtyId] FOREIGN KEY ([SpecialtyId]) REFERENCES [dbo].[Specialties] ([Id])
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_FacilitySpecialties_SpecialtyId' AND [object_id] = OBJECT_ID('dbo.FacilitySpecialties'))
BEGIN
    CREATE INDEX [IX_FacilitySpecialties_SpecialtyId] ON [dbo].[FacilitySpecialties] ([SpecialtyId]);
END
GO

IF NOT EXISTS (SELECT 1 FROM [dbo].[__EFMigrationsHistory] WHERE [MigrationId] = N'20261209084315_AddFacilitySpecialties')
BEGIN
    INSERT INTO [dbo].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209084315_AddFacilitySpecialties', N'10.0.16');
END
GO

/* 4. StoredImages: the database fallback for image storage. Additive and unused unless the host sets
      Uploads:Store=Database, which needs no rebuild. Harmless if it stays empty. */
IF OBJECT_ID('dbo.StoredImages') IS NULL
BEGIN
    CREATE TABLE [dbo].[StoredImages] (
        [Id] int NOT NULL IDENTITY,
        [Key] nvarchar(64) NOT NULL,
        [ContentType] nvarchar(64) NOT NULL,
        [ByteSize] int NOT NULL,
        [Bytes] varbinary(max) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_StoredImages] PRIMARY KEY ([Id])
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_StoredImages_Key' AND [object_id] = OBJECT_ID('dbo.StoredImages'))
BEGIN
    CREATE UNIQUE INDEX [IX_StoredImages_Key] ON [dbo].[StoredImages] ([Key]);
END
GO

IF NOT EXISTS (SELECT 1 FROM [dbo].[__EFMigrationsHistory] WHERE [MigrationId] = N'20261209084536_AddStoredImages')
BEGIN
    INSERT INTO [dbo].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209084536_AddStoredImages', N'10.0.16');
END
GO

/* 5. Verification: every statement below must return the expected value. */
SELECT COL_LENGTH('dbo.Users', 'SecurityStamp') AS SecurityStampBytes;
SELECT COUNT(*) AS MigrationRows FROM [dbo].[__EFMigrationsHistory] WHERE [MigrationId] = N'20261209083933_AddProviderPortalAuth';
SELECT CASE WHEN OBJECT_ID('dbo.FacilitySpecialties') IS NULL THEN 0 ELSE 1 END AS FacilitySpecialtiesExists;
SELECT COUNT(*) AS FacilitySpecialtiesRows FROM [dbo].[__EFMigrationsHistory] WHERE [MigrationId] = N'20261209084315_AddFacilitySpecialties';
SELECT CASE WHEN OBJECT_ID('dbo.StoredImages') IS NULL THEN 0 ELSE 1 END AS StoredImagesExists;
GO

COMMIT TRANSACTION;
GO
