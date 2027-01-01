using Microsoft.EntityFrameworkCore;

namespace Data.Dashboard.Repositories;

public static class DataDashboardSchema
{
    public static async Task EnsureDashboardSchemaAsync(
        this DataDashboardDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        if (!dbContext.Database.IsSqlServer())
        {
            return;
        }

        const string schemaUpgrade = """
            IF OBJECT_ID(N'dbo.Dashboards', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[Dashboards] (
                    [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_Dashboards] PRIMARY KEY,
                    [Name] nvarchar(200) NOT NULL,
                    [OwnerUserId] uniqueidentifier NOT NULL,
                    [CreatedAtUtc] datetimeoffset NOT NULL,
                    [UpdatedAtUtc] datetimeoffset NOT NULL
                );
            END;
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Dashboards_OwnerUserId')
                CREATE INDEX [IX_Dashboards_OwnerUserId] ON [dbo].[Dashboards] ([OwnerUserId]);

            IF OBJECT_ID(N'dbo.DashboardComponents', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[DashboardComponents] (
                    [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_DashboardComponents] PRIMARY KEY,
                    [DashboardId] uniqueidentifier NOT NULL,
                    [SavedQueryId] uniqueidentifier NOT NULL,
                    [Type] int NOT NULL,
                    [Title] nvarchar(200) NOT NULL,
                    [X] int NOT NULL,
                    [Y] int NOT NULL,
                    [Width] int NOT NULL,
                    [Height] int NOT NULL,
                    [ConfigurationJson] nvarchar(max) NOT NULL,
                    CONSTRAINT [FK_DashboardComponents_Dashboards]
                        FOREIGN KEY ([DashboardId]) REFERENCES [dbo].[Dashboards] ([Id]) ON DELETE CASCADE
                );
            END;
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_DashboardComponents_DashboardId')
                CREATE INDEX [IX_DashboardComponents_DashboardId] ON [dbo].[DashboardComponents] ([DashboardId]);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_DashboardComponents_SavedQueryId')
                CREATE INDEX [IX_DashboardComponents_SavedQueryId] ON [dbo].[DashboardComponents] ([SavedQueryId]);

            IF OBJECT_ID(N'dbo.DashboardShares', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[DashboardShares] (
                    [DashboardId] uniqueidentifier NOT NULL,
                    [UserId] uniqueidentifier NOT NULL,
                    [CanEdit] bit NOT NULL,
                    CONSTRAINT [PK_DashboardShares] PRIMARY KEY ([DashboardId], [UserId]),
                    CONSTRAINT [FK_DashboardShares_Dashboards]
                        FOREIGN KEY ([DashboardId]) REFERENCES [dbo].[Dashboards] ([Id]) ON DELETE CASCADE
                );
            END;
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_DashboardShares_UserId')
                CREATE INDEX [IX_DashboardShares_UserId] ON [dbo].[DashboardShares] ([UserId]);
            """;

        await dbContext.Database.ExecuteSqlRawAsync(schemaUpgrade, cancellationToken);
    }

    public static async Task EnsureVisualQuerySchemaAsync(
        this DataDashboardDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        if (!dbContext.Database.IsSqlServer())
        {
            return;
        }

        const string schemaUpgrade = """
            IF OBJECT_ID(N'dbo.SavedQueries', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[SavedQueries] (
                    [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_SavedQueries] PRIMARY KEY,
                    [Name] nvarchar(200) NOT NULL,
                    [ConnectionId] uniqueidentifier NOT NULL,
                    [DefinitionJson] nvarchar(max) NOT NULL,
                    [CreatedByUserId] uniqueidentifier NOT NULL,
                    [CreatedAtUtc] datetimeoffset NOT NULL,
                    [UpdatedAtUtc] datetimeoffset NOT NULL
                );
            END;
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_SavedQueries_ConnectionId')
                CREATE INDEX [IX_SavedQueries_ConnectionId]
                    ON [dbo].[SavedQueries] ([ConnectionId]);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_SavedQueries_CreatedByUserId_UpdatedAtUtc')
                CREATE INDEX [IX_SavedQueries_CreatedByUserId_UpdatedAtUtc]
                    ON [dbo].[SavedQueries] ([CreatedByUserId], [UpdatedAtUtc]);
            """;

        await dbContext.Database.ExecuteSqlRawAsync(schemaUpgrade, cancellationToken);
    }

    public static async Task EnsureConnectionAuditSchemaAsync(
        this DataDashboardDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        if (!dbContext.Database.IsSqlServer())
        {
            return;
        }

        const string schemaUpgrade = """
            IF OBJECT_ID(N'dbo.SqlServerConnections', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[SqlServerConnections] (
                    [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_SqlServerConnections] PRIMARY KEY,
                    [Name] nvarchar(200) NOT NULL,
                    [Server] nvarchar(512) NOT NULL,
                    [Database] nvarchar(128) NOT NULL,
                    [AuthenticationType] int NOT NULL,
                    [UserName] nvarchar(256) NULL,
                    [EncryptedConnectionString] nvarchar(max) NOT NULL,
                    [IsActive] bit NOT NULL,
                    [CreatedAtUtc] datetimeoffset NOT NULL,
                    [UpdatedAtUtc] datetimeoffset NOT NULL
                );
            END;
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_SqlServerConnections_Name')
                CREATE UNIQUE INDEX [IX_SqlServerConnections_Name]
                    ON [dbo].[SqlServerConnections] ([Name]);

            IF OBJECT_ID(N'dbo.AuditEvents', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[AuditEvents] (
                    [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_AuditEvents] PRIMARY KEY,
                    [ActorId] uniqueidentifier NULL,
                    [Actor] nvarchar(320) NULL,
                    [Action] nvarchar(100) NOT NULL,
                    [TargetType] nvarchar(100) NULL,
                    [TargetId] nvarchar(200) NULL,
                    [OccurredAtUtc] datetimeoffset NOT NULL,
                    [Outcome] nvarchar(32) NOT NULL,
                    [MetadataJson] nvarchar(2000) NULL,
                    [SourceIpAddress] nvarchar(64) NULL,
                    [CorrelationId] nvarchar(128) NULL
                );
            END;
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_AuditEvents_OccurredAtUtc')
                CREATE INDEX [IX_AuditEvents_OccurredAtUtc]
                    ON [dbo].[AuditEvents] ([OccurredAtUtc]);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_AuditEvents_Action_OccurredAtUtc')
                CREATE INDEX [IX_AuditEvents_Action_OccurredAtUtc]
                    ON [dbo].[AuditEvents] ([Action], [OccurredAtUtc]);
            """;

        await dbContext.Database.ExecuteSqlRawAsync(schemaUpgrade, cancellationToken);
    }

    public static async Task EnsureAuthenticationSchemaAsync(
        this DataDashboardDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        if (!dbContext.Database.IsSqlServer())
        {
            return;
        }

        const string schemaUpgrade = """
            IF COL_LENGTH(N'dbo.ApplicationUsers', N'PasswordHash') IS NULL
                ALTER TABLE [dbo].[ApplicationUsers] ADD [PasswordHash] nvarchar(512) NOT NULL
                    CONSTRAINT [DF_ApplicationUsers_PasswordHash] DEFAULT N'';
            IF COL_LENGTH(N'dbo.ApplicationUsers', N'MustChangePassword') IS NULL
                ALTER TABLE [dbo].[ApplicationUsers] ADD [MustChangePassword] bit NOT NULL
                    CONSTRAINT [DF_ApplicationUsers_MustChangePassword] DEFAULT 1;
            IF COL_LENGTH(N'dbo.ApplicationUsers', N'FailedLoginAttempts') IS NULL
                ALTER TABLE [dbo].[ApplicationUsers] ADD [FailedLoginAttempts] int NOT NULL
                    CONSTRAINT [DF_ApplicationUsers_FailedLoginAttempts] DEFAULT 0;
            IF COL_LENGTH(N'dbo.ApplicationUsers', N'LockoutEndsAtUtc') IS NULL
                ALTER TABLE [dbo].[ApplicationUsers] ADD [LockoutEndsAtUtc] datetimeoffset NULL;
            IF COL_LENGTH(N'dbo.ApplicationUsers', N'PasswordResetTokenHash') IS NULL
                ALTER TABLE [dbo].[ApplicationUsers] ADD [PasswordResetTokenHash] nvarchar(64) NULL;
            IF COL_LENGTH(N'dbo.ApplicationUsers', N'PasswordResetExpiresAtUtc') IS NULL
                ALTER TABLE [dbo].[ApplicationUsers] ADD [PasswordResetExpiresAtUtc] datetimeoffset NULL;

            IF OBJECT_ID(N'dbo.RefreshTokens', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[RefreshTokens] (
                    [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_RefreshTokens] PRIMARY KEY,
                    [UserId] uniqueidentifier NOT NULL,
                    [TokenHash] nvarchar(64) NOT NULL,
                    [CreatedAtUtc] datetimeoffset NOT NULL,
                    [ExpiresAtUtc] datetimeoffset NOT NULL,
                    [RevokedAtUtc] datetimeoffset NULL,
                    [ReplacedByTokenHash] nvarchar(64) NULL,
                    CONSTRAINT [FK_RefreshTokens_ApplicationUsers_UserId]
                        FOREIGN KEY ([UserId]) REFERENCES [dbo].[ApplicationUsers] ([Id]) ON DELETE CASCADE
                );
            END;

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_RefreshTokens_TokenHash')
                CREATE UNIQUE INDEX [IX_RefreshTokens_TokenHash] ON [dbo].[RefreshTokens] ([TokenHash]);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_RefreshTokens_UserId')
                CREATE INDEX [IX_RefreshTokens_UserId] ON [dbo].[RefreshTokens] ([UserId]);
            """;

        await dbContext.Database.ExecuteSqlRawAsync(schemaUpgrade, cancellationToken);
    }
}
