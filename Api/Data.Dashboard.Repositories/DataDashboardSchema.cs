using Microsoft.EntityFrameworkCore;

namespace Data.Dashboard.Repositories;

public static class DataDashboardSchema
{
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
