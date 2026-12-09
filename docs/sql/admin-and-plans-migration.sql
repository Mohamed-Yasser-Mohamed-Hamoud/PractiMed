/*
  PractiMed - Admin panel and Free/Gold plans (additive schema change).

  What it does
    - adds the plan state to Facilities (Plan, PlanStartedAt, PlanExpiresAt, PlanNote, HighlightsAr)
    - adds TrainingOpportunities.IsPromoted
    - creates Articles, PlanChangeLogs, FacilityDailyMetrics, FacilityMetricTotals,
      AdminPermissions and AdminAuditLogs
    - adds the SuperAdmin role (the Admin role already exists)
    - records the matching EF migration so the model snapshot and the database agree

  Safety
    - one transaction, SET XACT_ABORT ON: a failure rolls the whole thing back
    - every statement is guarded, so the script is idempotent and can run twice
    - nothing is dropped, no column changes type, no row is deleted
    - existing rows get Plan = 'Free', which is exactly today's behaviour
    - run it in the hosting panel BEFORE deploying the new build

  Order matters only inside the transaction: columns first, then tables, then indexes.
  The app itself never migrates in Production (Program.cs migrates in Development only).
*/

SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;
GO

/* 1. Facilities: the plan state. Server-owned; no provider request model carries these columns. */
IF COL_LENGTH('dbo.Facilities', 'Plan') IS NULL
BEGIN
    ALTER TABLE [dbo].[Facilities]
        ADD [Plan] nvarchar(16) NOT NULL
        CONSTRAINT [DF_Facilities_Plan] DEFAULT (N'Free');
END
GO

IF COL_LENGTH('dbo.Facilities', 'PlanStartedAt') IS NULL
BEGIN
    ALTER TABLE [dbo].[Facilities] ADD [PlanStartedAt] datetime2 NULL;
END
GO

IF COL_LENGTH('dbo.Facilities', 'PlanExpiresAt') IS NULL
BEGIN
    ALTER TABLE [dbo].[Facilities] ADD [PlanExpiresAt] datetime2 NULL;
END
GO

IF COL_LENGTH('dbo.Facilities', 'PlanNote') IS NULL
BEGIN
    ALTER TABLE [dbo].[Facilities] ADD [PlanNote] nvarchar(300) NULL;
END
GO

IF COL_LENGTH('dbo.Facilities', 'HighlightsAr') IS NULL
BEGIN
    ALTER TABLE [dbo].[Facilities] ADD [HighlightsAr] nvarchar(1000) NULL;
END
GO

/* Any row that existed before this script is on Free, with no expiry. */
UPDATE [dbo].[Facilities] SET [Plan] = N'Free' WHERE [Plan] IS NULL OR LTRIM(RTRIM([Plan])) = N'';
GO

/* 2. TrainingOpportunities.IsPromoted: ignored unless the facility is on an active Gold plan. */
IF COL_LENGTH('dbo.TrainingOpportunities', 'IsPromoted') IS NULL
BEGIN
    ALTER TABLE [dbo].[TrainingOpportunities]
        ADD [IsPromoted] bit NOT NULL
        CONSTRAINT [DF_TrainingOpportunities_IsPromoted] DEFAULT (0);
END
GO

/* 3. Articles: Gold provider content, admin-reviewed before it is published. */
IF OBJECT_ID('dbo.Articles') IS NULL
BEGIN
    CREATE TABLE [dbo].[Articles] (
        [Id] int NOT NULL IDENTITY,
        [FacilityId] int NOT NULL,
        [TitleAr] nvarchar(200) NOT NULL,
        [Slug] nvarchar(220) NOT NULL,
        [SummaryAr] nvarchar(400) NOT NULL,
        [BodyAr] nvarchar(max) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [RejectionReason] nvarchar(400) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [SubmittedAt] datetime2 NULL,
        [PublishedAt] datetime2 NULL,
        [ReviewedByUserId] int NULL,
        CONSTRAINT [PK_Articles] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Articles_Facilities_FacilityId] FOREIGN KEY ([FacilityId])
            REFERENCES [dbo].[Facilities] ([Id]) ON DELETE CASCADE
    );
END
GO

/* 4. PlanChangeLogs: the provider's subscription history and the admin's paper trail. */
IF OBJECT_ID('dbo.PlanChangeLogs') IS NULL
BEGIN
    CREATE TABLE [dbo].[PlanChangeLogs] (
        [Id] bigint NOT NULL IDENTITY,
        [FacilityId] int NOT NULL,
        [FromPlan] nvarchar(16) NOT NULL,
        [ToPlan] nvarchar(16) NOT NULL,
        [StartsAt] datetime2 NULL,
        [ExpiresAt] datetime2 NULL,
        [Note] nvarchar(300) NULL,
        [ChangedByUserId] int NULL,
        [ChangedByEmail] nvarchar(200) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_PlanChangeLogs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PlanChangeLogs_Facilities_FacilityId] FOREIGN KEY ([FacilityId])
            REFERENCES [dbo].[Facilities] ([Id]) ON DELETE CASCADE
    );
END
GO

/* 5. FacilityDailyMetrics: one row per facility, metric, day and visitor hash. */
IF OBJECT_ID('dbo.FacilityDailyMetrics') IS NULL
BEGIN
    CREATE TABLE [dbo].[FacilityDailyMetrics] (
        [Id] bigint NOT NULL IDENTITY,
        [FacilityId] int NOT NULL,
        [Metric] tinyint NOT NULL,
        [EventDate] date NOT NULL,
        [VisitorHash] nvarchar(16) NOT NULL,
        CONSTRAINT [PK_FacilityDailyMetrics] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_FacilityDailyMetrics_Facilities_FacilityId] FOREIGN KEY ([FacilityId])
            REFERENCES [dbo].[Facilities] ([Id]) ON DELETE CASCADE
    );
END
GO

/* 6. FacilityMetricTotals: lifetime counters that survive pruning of old daily rows. */
IF OBJECT_ID('dbo.FacilityMetricTotals') IS NULL
BEGIN
    CREATE TABLE [dbo].[FacilityMetricTotals] (
        [FacilityId] int NOT NULL,
        [Metric] tinyint NOT NULL,
        [Total] bigint NOT NULL,
        CONSTRAINT [PK_FacilityMetricTotals] PRIMARY KEY ([FacilityId], [Metric])
    );
END
GO

/* 7. AdminPermissions: one granted permission per admin account. */
IF OBJECT_ID('dbo.AdminPermissions') IS NULL
BEGIN
    CREATE TABLE [dbo].[AdminPermissions] (
        [Id] int NOT NULL IDENTITY,
        [UserId] int NOT NULL,
        [Permission] nvarchar(60) NOT NULL,
        CONSTRAINT [PK_AdminPermissions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AdminPermissions_Users_UserId] FOREIGN KEY ([UserId])
            REFERENCES [dbo].[Users] ([Id]) ON DELETE CASCADE
    );
END
GO

/* 8. AdminAuditLogs: who did what, to which record, when. No foreign key, so the log survives
      an account deletion and stays readable. */
IF OBJECT_ID('dbo.AdminAuditLogs') IS NULL
BEGIN
    CREATE TABLE [dbo].[AdminAuditLogs] (
        [Id] bigint NOT NULL IDENTITY,
        [ActorUserId] int NULL,
        [ActorEmail] nvarchar(200) NOT NULL,
        [ActorRole] nvarchar(50) NOT NULL,
        [Action] nvarchar(60) NOT NULL,
        [TargetType] nvarchar(40) NULL,
        [TargetId] int NULL,
        [Details] nvarchar(500) NULL,
        [IpAddress] nvarchar(45) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_AdminAuditLogs] PRIMARY KEY ([Id])
    );
END
GO

/* 9. Indexes. Each one is guarded on its own name and table. */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Facilities_Plan_PlanExpiresAt' AND [object_id] = OBJECT_ID('dbo.Facilities'))
    CREATE INDEX [IX_Facilities_Plan_PlanExpiresAt] ON [dbo].[Facilities] ([Plan], [PlanExpiresAt]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Articles_Slug' AND [object_id] = OBJECT_ID('dbo.Articles'))
    CREATE UNIQUE INDEX [IX_Articles_Slug] ON [dbo].[Articles] ([Slug]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Articles_FacilityId_Status' AND [object_id] = OBJECT_ID('dbo.Articles'))
    CREATE INDEX [IX_Articles_FacilityId_Status] ON [dbo].[Articles] ([FacilityId], [Status]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Articles_Status_PublishedAt' AND [object_id] = OBJECT_ID('dbo.Articles'))
    CREATE INDEX [IX_Articles_Status_PublishedAt] ON [dbo].[Articles] ([Status], [PublishedAt]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_PlanChangeLogs_FacilityId_CreatedAt' AND [object_id] = OBJECT_ID('dbo.PlanChangeLogs'))
    CREATE INDEX [IX_PlanChangeLogs_FacilityId_CreatedAt] ON [dbo].[PlanChangeLogs] ([FacilityId], [CreatedAt]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_FacilityDailyMetrics_FacilityId_EventDate' AND [object_id] = OBJECT_ID('dbo.FacilityDailyMetrics'))
    CREATE INDEX [IX_FacilityDailyMetrics_FacilityId_EventDate] ON [dbo].[FacilityDailyMetrics] ([FacilityId], [EventDate]);
GO

/* The unique index is what makes a refresh a no-op: same visitor, same day, same metric = one row. */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_FacilityDailyMetrics_FacilityId_Metric_EventDate_VisitorHash' AND [object_id] = OBJECT_ID('dbo.FacilityDailyMetrics'))
    CREATE UNIQUE INDEX [IX_FacilityDailyMetrics_FacilityId_Metric_EventDate_VisitorHash]
        ON [dbo].[FacilityDailyMetrics] ([FacilityId], [Metric], [EventDate], [VisitorHash]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_AdminPermissions_UserId_Permission' AND [object_id] = OBJECT_ID('dbo.AdminPermissions'))
    CREATE UNIQUE INDEX [IX_AdminPermissions_UserId_Permission] ON [dbo].[AdminPermissions] ([UserId], [Permission]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_AdminAuditLogs_CreatedAt' AND [object_id] = OBJECT_ID('dbo.AdminAuditLogs'))
    CREATE INDEX [IX_AdminAuditLogs_CreatedAt] ON [dbo].[AdminAuditLogs] ([CreatedAt]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_AdminAuditLogs_Action' AND [object_id] = OBJECT_ID('dbo.AdminAuditLogs'))
    CREATE INDEX [IX_AdminAuditLogs_Action] ON [dbo].[AdminAuditLogs] ([Action]);
GO

/* 10. The SuperAdmin role. The Admin role already exists from the first seed. No account is created
       here: the first Super Admin is provisioned through the guarded setup endpoint, with a password
       the owner chooses, and only while no Super Admin exists. */
IF NOT EXISTS (SELECT 1 FROM [dbo].[Roles] WHERE [Name] = N'SuperAdmin')
BEGIN
    INSERT INTO [dbo].[Roles] ([Name], [Description])
    VALUES (N'SuperAdmin', N'المدير الأعلى للمنصة (مالك الموقع)');
END
GO

/* 11. Record the EF migration, so a later `dotnet ef` run sees the database as up to date. */
IF OBJECT_ID('dbo.__EFMigrationsHistory') IS NULL
BEGIN
    CREATE TABLE [dbo].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM [dbo].[__EFMigrationsHistory] WHERE [MigrationId] = N'20261209111657_AddAdminPanelAndPlans')
BEGIN
    INSERT INTO [dbo].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209111657_AddAdminPanelAndPlans', N'10.0.16');
END
GO

/* 12. Verification: run these and check each value before you deploy.
       Expected: 16, 1000, 16, 1, 1, 1, 1, 1, 1, 1, 1, 1. */
SELECT COL_LENGTH('dbo.Facilities', 'Plan')                AS Facilities_Plan;
SELECT COL_LENGTH('dbo.Facilities', 'HighlightsAr')        AS Facilities_HighlightsAr;
SELECT COL_LENGTH('dbo.Facilities', 'PlanNote')            AS Facilities_PlanNote;
SELECT CASE WHEN OBJECT_ID('dbo.Articles') IS NULL THEN 0 ELSE 1 END             AS Articles;
SELECT CASE WHEN OBJECT_ID('dbo.PlanChangeLogs') IS NULL THEN 0 ELSE 1 END       AS PlanChangeLogs;
SELECT CASE WHEN OBJECT_ID('dbo.FacilityDailyMetrics') IS NULL THEN 0 ELSE 1 END AS FacilityDailyMetrics;
SELECT CASE WHEN OBJECT_ID('dbo.FacilityMetricTotals') IS NULL THEN 0 ELSE 1 END AS FacilityMetricTotals;
SELECT CASE WHEN OBJECT_ID('dbo.AdminPermissions') IS NULL THEN 0 ELSE 1 END     AS AdminPermissions;
SELECT CASE WHEN OBJECT_ID('dbo.AdminAuditLogs') IS NULL THEN 0 ELSE 1 END       AS AdminAuditLogs;
SELECT COUNT(*) AS SuperAdminRole FROM [dbo].[Roles] WHERE [Name] = N'SuperAdmin';
SELECT COUNT(*) AS MigrationRow FROM [dbo].[__EFMigrationsHistory] WHERE [MigrationId] = N'20261209111657_AddAdminPanelAndPlans';
SELECT COUNT(*) AS FacilitiesOnFree FROM [dbo].[Facilities] WHERE [Plan] = N'Free';
GO

COMMIT TRANSACTION;
GO

/* ------------------------------------------------------------------------------------------------
   Optional maintenance, never part of the deploy: the dashboard reads at most 365 days of daily
   rows, and lifetime totals live in FacilityMetricTotals. When the table gets heavy, prune old days
   with this (it does not touch totals):

   DELETE TOP (10000) FROM [dbo].[FacilityDailyMetrics] WHERE [EventDate] < DATEADD(day, -365, CAST(GETUTCDATE() AS date));

   Run it in a loop, or as a monthly job in the hosting panel. Nothing in the app depends on those
   rows being present.
------------------------------------------------------------------------------------------------ */
