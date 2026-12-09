-- One new table: a second role held by an existing account, so a student can add a facility and
-- reach the provider area without a second account. Additive only: no existing table, column,
-- index or query is touched. Guarded, so running it twice is harmless.
IF OBJECT_ID(N'dbo.UserRoleGrants', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.UserRoleGrants
    (
        Id               INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_UserRoleGrants PRIMARY KEY,
        UserId           INT NOT NULL,
        RoleId           INT NOT NULL,
        GrantedAt        DATETIME2 NOT NULL CONSTRAINT DF_UserRoleGrants_GrantedAt DEFAULT (SYSUTCDATETIME()),
        GrantedByUserId  INT NULL,
        RevokedAt        DATETIME2 NULL,
        CONSTRAINT FK_UserRoleGrants_Users FOREIGN KEY (UserId) REFERENCES dbo.Users (Id) ON DELETE CASCADE,
        CONSTRAINT FK_UserRoleGrants_Roles FOREIGN KEY (RoleId) REFERENCES dbo.Roles (Id)
    );

    CREATE UNIQUE INDEX UX_UserRoleGrants_User_Role
        ON dbo.UserRoleGrants (UserId, RoleId)
        WHERE RevokedAt IS NULL;
END;
