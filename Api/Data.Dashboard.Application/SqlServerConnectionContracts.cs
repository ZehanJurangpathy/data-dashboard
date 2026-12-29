using Data.Dashboard.Domain;

namespace Data.Dashboard.Application;

public sealed record SqlServerConnectionDto(
    Guid Id,
    string Name,
    string Server,
    string Database,
    SqlServerAuthenticationType AuthenticationType,
    string? UserName,
    bool IsActive,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

public sealed record SqlServerConnectionSettings(
    string Name,
    string Server,
    string Database,
    SqlServerAuthenticationType AuthenticationType,
    string? UserName,
    string? Password);

public interface ISqlServerConnectionRepository
{
    Task<IReadOnlyList<SqlServerConnectionDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<SqlServerConnectionDto> CreateAsync(
        SqlServerConnectionSettings settings,
        CancellationToken cancellationToken);
    Task<SqlServerConnectionDto?> UpdateAsync(
        Guid id,
        SqlServerConnectionSettings settings,
        bool isActive,
        CancellationToken cancellationToken);
    Task<bool> SetActiveAsync(Guid id, bool isActive, CancellationToken cancellationToken);
}

public interface ISqlServerConnectionTester
{
    Task TestAsync(SqlServerConnectionSettings settings, CancellationToken cancellationToken);
}

public interface IConnectionSecretProtector
{
    string Protect(string plaintext);
    string Unprotect(string ciphertext);
}
