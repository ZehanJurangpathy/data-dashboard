using Data.Dashboard.Application;
using Data.Dashboard.Domain;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Data.Dashboard.Repositories;

public sealed class SqlServerConnectionRepository(
    DataDashboardDbContext dbContext,
    IConnectionSecretProtector secretProtector,
    TimeProvider timeProvider) : ISqlServerConnectionRepository
{
    public async Task<IReadOnlyList<SqlServerConnectionDto>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        var connections = await dbContext.SqlServerConnections
            .AsNoTracking()
            .OrderBy(connection => connection.Name)
            .ToListAsync(cancellationToken);

        return connections.Select(ToDto).ToList();
    }

    public async Task<SqlServerConnectionDto> CreateAsync(
        SqlServerConnectionSettings settings,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var connection = new SqlServerConnection
        {
            Id = Guid.NewGuid(),
            Name = settings.Name.Trim(),
            Server = settings.Server.Trim(),
            Database = settings.Database.Trim(),
            AuthenticationType = settings.AuthenticationType,
            UserName = settings.AuthenticationType == SqlServerAuthenticationType.SqlPassword
                ? settings.UserName!.Trim()
                : null,
            EncryptedConnectionString = secretProtector.Protect(BuildConnectionString(settings)),
            IsActive = true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        dbContext.SqlServerConnections.Add(connection);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(connection);
    }

    public async Task<SqlServerConnectionDto?> UpdateAsync(
        Guid id,
        SqlServerConnectionSettings settings,
        bool isActive,
        CancellationToken cancellationToken)
    {
        var connection = await dbContext.SqlServerConnections
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (connection is null)
        {
            return null;
        }

        var password = settings.Password;
        if (settings.AuthenticationType == SqlServerAuthenticationType.SqlPassword
            && string.IsNullOrEmpty(password))
        {
            var sameUser = connection.AuthenticationType == SqlServerAuthenticationType.SqlPassword
                && string.Equals(connection.UserName, settings.UserName?.Trim(), StringComparison.Ordinal);
            if (!sameUser)
            {
                throw new ArgumentException(
                    "A password is required when changing the SQL Server login.",
                    nameof(settings.Password));
            }

            var existingBuilder = new SqlConnectionStringBuilder(
                secretProtector.Unprotect(connection.EncryptedConnectionString));
            password = existingBuilder.Password;
        }

        var effectiveSettings = settings with { Password = password };
        connection.Name = settings.Name.Trim();
        connection.Server = settings.Server.Trim();
        connection.Database = settings.Database.Trim();
        connection.AuthenticationType = settings.AuthenticationType;
        connection.UserName = settings.AuthenticationType == SqlServerAuthenticationType.SqlPassword
            ? settings.UserName!.Trim()
            : null;
        connection.EncryptedConnectionString = secretProtector.Protect(
            BuildConnectionString(effectiveSettings));
        connection.IsActive = isActive;
        connection.UpdatedAtUtc = timeProvider.GetUtcNow();
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(connection);
    }

    public async Task<bool> SetActiveAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken)
    {
        var connection = await dbContext.SqlServerConnections
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (connection is null)
        {
            return false;
        }

        connection.IsActive = isActive;
        connection.UpdatedAtUtc = timeProvider.GetUtcNow();
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    internal static string BuildConnectionString(
        SqlServerConnectionSettings settings,
        bool trustServerCertificate = false)
    {
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = settings.Server.Trim(),
            InitialCatalog = settings.Database.Trim(),
            Encrypt = true,
            TrustServerCertificate = trustServerCertificate,
            PersistSecurityInfo = false,
            ApplicationIntent = ApplicationIntent.ReadOnly,
            ConnectTimeout = 15
        };

        if (settings.AuthenticationType == SqlServerAuthenticationType.WindowsIntegrated)
        {
            builder.IntegratedSecurity = true;
        }
        else
        {
            if (string.IsNullOrWhiteSpace(settings.UserName) || settings.Password is null)
            {
                throw new ArgumentException(
                    "A SQL Server username and password are required.",
                    nameof(settings));
            }

            builder.UserID = settings.UserName.Trim();
            builder.Password = settings.Password;
        }

        return builder.ConnectionString;
    }

    private static SqlServerConnectionDto ToDto(SqlServerConnection connection) =>
        new(
            connection.Id,
            connection.Name,
            connection.Server,
            connection.Database,
            connection.AuthenticationType,
            connection.UserName,
            connection.IsActive,
            connection.CreatedAtUtc,
            connection.UpdatedAtUtc);
}
