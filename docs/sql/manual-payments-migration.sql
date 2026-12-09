/*
  PractiMed - manual wallet payments - additive schema change.
  Safe to run more than once: every statement is guarded, nothing is dropped or altered, no existing
  row is modified. Run against PractiMedDb in the hosting panel before deploying the new build; in
  Development EF applies the same change as the AddManualPayments migration.

  Adds exactly two tables and two indexes:
    PlatformSettings - the admin-editable settings (Gold price, wallet number, wallet holder, days).
    PaymentRequests  - one claimed wallet transfer, its receipt, and the admin decision on it.
  Nothing on Facilities, Users, PlanChangeLogs, StoredImages, AdminAuditLogs or any other existing
  table changes.
*/

SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;
GO

/* 1. PlatformSettings - one row per setting, keyed by name. */
IF OBJECT_ID('dbo.PlatformSettings') IS NULL
BEGIN
    CREATE TABLE [dbo].[PlatformSettings] (
        [Key] nvarchar(64) NOT NULL,
        [Value] nvarchar(400) NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [UpdatedByEmail] nvarchar(200) NULL,
        CONSTRAINT [PK_PlatformSettings] PRIMARY KEY ([Key])
    );
END
GO

/* 2. PaymentRequests - a claimed transfer, private receipt, and the admin decision. */
IF OBJECT_ID('dbo.PaymentRequests') IS NULL
BEGIN
    CREATE TABLE [dbo].[PaymentRequests] (
        [Id] int NOT NULL IDENTITY(1, 1),
        [Kind] nvarchar(30) NOT NULL,
        [FacilityId] int NULL,
        [SubmittedByUserId] int NULL,
        [Plan] nvarchar(20) NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [Currency] nvarchar(8) NOT NULL,
        [Reference] nvarchar(100) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [ReceiptImageId] int NULL,
        [SubmittedAt] datetime2 NOT NULL,
        [ReviewedAt] datetime2 NULL,
        [ReviewedByUserId] int NULL,
        [ReviewedByEmail] nvarchar(200) NULL,
        [RejectionReason] nvarchar(500) NULL,
        [ActivatedUntil] datetime2 NULL,
        CONSTRAINT [PK_PaymentRequests] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PaymentRequests_Facilities_FacilityId] FOREIGN KEY ([FacilityId])
            REFERENCES [dbo].[Facilities] ([Id]) ON DELETE CASCADE
    );
END
GO

/* 3. Indexes the queries use. */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PaymentRequests_FacilityId' AND object_id = OBJECT_ID('dbo.PaymentRequests'))
BEGIN
    CREATE INDEX [IX_PaymentRequests_FacilityId] ON [dbo].[PaymentRequests] ([FacilityId]);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PaymentRequests_Status_SubmittedAt' AND object_id = OBJECT_ID('dbo.PaymentRequests'))
BEGIN
    CREATE INDEX [IX_PaymentRequests_Status_SubmittedAt] ON [dbo].[PaymentRequests] ([Status], [SubmittedAt]);
END
GO

COMMIT TRANSACTION;
GO
