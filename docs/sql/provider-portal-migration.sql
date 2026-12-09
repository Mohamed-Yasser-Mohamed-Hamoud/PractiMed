/*
  PractiMed Phase 3 (provider portal) - additive schema change.
  Safe to run more than once: every statement is guarded, nothing is dropped,
  no existing row is modified except to fill a column that was just added.
  Run against PractiMedDb in the hosting panel before deploying the new build.
*/

SET XACT_ABORT ON;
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

/* 3. Verification: both statements must return one row. */
SELECT COL_LENGTH('dbo.Users', 'SecurityStamp') AS SecurityStampBytes;
SELECT COUNT(*) AS MigrationRows FROM [dbo].[__EFMigrationsHistory] WHERE [MigrationId] = N'20261209083933_AddProviderPortalAuth';
GO
