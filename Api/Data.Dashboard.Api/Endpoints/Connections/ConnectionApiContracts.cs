using Data.Dashboard.Domain;

namespace Data.Dashboard.Api.Endpoints.Connections;

public sealed record SqlServerConnectionRequest(
    string Name,
    string Server,
    string Database,
    SqlServerAuthenticationType AuthenticationType,
    string? UserName,
    string? Password,
    bool IsActive = true);

public sealed record TestSqlServerConnectionRequest(
    string Name,
    string Server,
    string Database,
    SqlServerAuthenticationType AuthenticationType,
    string? UserName,
    string? Password);

public sealed record SetSqlServerConnectionStatusRequest(bool IsActive);

public sealed record SqlServerConnectionOption(Guid Id, string Name);
