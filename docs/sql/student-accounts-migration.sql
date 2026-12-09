/*
  PractiMed - student accounts and profile comments - additive schema change.
  Safe to run more than once: every statement is guarded, nothing is dropped, no existing row is
  modified. Run against PractiMedDb in the hosting panel before deploying the new build, or let the
  app apply it in Development where EF runs the migration itself.

  Adds exactly two tables:
    StudentProfiles - university and year of study, one row per account with the Student role.
    Reviews         - a comment on a student profile or a facility profile, with an optional 1..5 score.
  Nothing on Users, Facilities or any other existing table changes.
*/

SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;
GO

/* 1. StudentProfiles - one row per student account. */
IF OBJECT_ID('dbo.StudentProfiles') IS NULL
BEGIN
    CREATE TABLE [dbo].[StudentProfiles] (
        [Id] int NOT NULL IDENTITY(1, 1),
        [UserId] int NOT NULL,
        [University] nvarchar(150) NOT NULL,
        [AcademicYear] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_StudentProfiles] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StudentProfiles_Users_UserId] FOREIGN KEY ([UserId])
            REFERENCES [dbo].[Users] ([Id]) ON DELETE CASCADE
    );

    CREATE UNIQUE INDEX [IX_StudentProfiles_UserId] ON [dbo].[StudentProfiles] ([UserId]);
END
GO

/* 2. Reviews - a comment on a student profile (StudentUserId) or a facility profile (FacilityId). */
IF OBJECT_ID('dbo.Reviews') IS NULL
BEGIN
    CREATE TABLE [dbo].[Reviews] (
        [Id] int NOT NULL IDENTITY(1, 1),
        [TargetType] nvarchar(20) NOT NULL,
        [StudentUserId] int NULL,
        [FacilityId] int NULL,
        [AuthorUserId] int NOT NULL,
        [Rating] int NULL,
        [Note] nvarchar(1000) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_Reviews] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Reviews_Users_AuthorUserId] FOREIGN KEY ([AuthorUserId])
            REFERENCES [dbo].[Users] ([Id]),
        CONSTRAINT [FK_Reviews_Users_StudentUserId] FOREIGN KEY ([StudentUserId])
            REFERENCES [dbo].[Users] ([Id]),
        CONSTRAINT [FK_Reviews_Facilities_FacilityId] FOREIGN KEY ([FacilityId])
            REFERENCES [dbo].[Facilities] ([Id]) ON DELETE CASCADE
    );

    CREATE INDEX [IX_Reviews_AuthorUserId] ON [dbo].[Reviews] ([AuthorUserId]);
    CREATE INDEX [IX_Reviews_FacilityId] ON [dbo].[Reviews] ([FacilityId]);
    CREATE INDEX [IX_Reviews_StudentUserId] ON [dbo].[Reviews] ([StudentUserId]);
    CREATE INDEX [IX_Reviews_TargetType_FacilityId] ON [dbo].[Reviews] ([TargetType], [FacilityId]);
    CREATE INDEX [IX_Reviews_TargetType_StudentUserId] ON [dbo].[Reviews] ([TargetType], [StudentUserId]);
END
GO

/* 3. Record the EF migration so the model snapshot and the database agree. */
IF OBJECT_ID('dbo.__EFMigrationsHistory') IS NULL
BEGIN
    CREATE TABLE [dbo].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM [dbo].[__EFMigrationsHistory] WHERE [MigrationId] = N'20261209130204_AddStudentAccountsAndReviews')
BEGIN
    INSERT INTO [dbo].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209130204_AddStudentAccountsAndReviews', N'10.0.16');
END
GO

/* 4. The Student role the registration endpoint looks up. The seed already creates it; this only
      covers a database that was seeded before the role existed. */
IF NOT EXISTS (SELECT 1 FROM [dbo].[Roles] WHERE [Name] = N'Student')
BEGIN
    INSERT INTO [dbo].[Roles] ([Name], [Description])
    VALUES (N'Student', N'طالب أو باحث في التخصصات الطبية والصحية');
END
GO

COMMIT TRANSACTION;
GO

/* Verification: every value below must be 1. */
SELECT CASE WHEN OBJECT_ID('dbo.StudentProfiles') IS NULL THEN 0 ELSE 1 END AS StudentProfilesExists;
GO

SELECT CASE WHEN OBJECT_ID('dbo.Reviews') IS NULL THEN 0 ELSE 1 END AS ReviewsExists;
GO

SELECT CASE WHEN EXISTS (
    SELECT 1 FROM [dbo].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209130204_AddStudentAccountsAndReviews'
) THEN 1 ELSE 0 END AS MigrationRecorded;
GO
