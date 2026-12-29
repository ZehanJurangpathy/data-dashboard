using Data.Dashboard.Application;
using Data.Dashboard.Domain;
using MediatR;

namespace Data.Dashboard.Commands;

public sealed record CreateSqlServerConnectionCommand(
    SqlServerConnectionSettings Settings) : IRequest<SqlServerConnectionDto>;

public sealed class CreateSqlServerConnectionCommandHandler(
    ISqlServerConnectionRepository repository)
    : IRequestHandler<CreateSqlServerConnectionCommand, SqlServerConnectionDto>
{
    public async Task<SqlServerConnectionDto> Handle(
        CreateSqlServerConnectionCommand request,
        CancellationToken cancellationToken)
    {
        Validate(request.Settings, passwordRequired: true);
        var existing = await repository.GetAllAsync(cancellationToken);
        if (existing.Any(connection =>
                string.Equals(connection.Name, request.Settings.Name.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            throw new ArgumentException("A connection with this name already exists.", nameof(request.Settings.Name));
        }

        return await repository.CreateAsync(request.Settings, cancellationToken);
    }

    internal static void Validate(SqlServerConnectionSettings settings, bool passwordRequired)
    {
        if (string.IsNullOrWhiteSpace(settings.Name) || settings.Name.Trim().Length > 200)
        {
            throw new ArgumentException("Connection name is required and must be 200 characters or fewer.", nameof(settings.Name));
        }

        if (string.IsNullOrWhiteSpace(settings.Server) || settings.Server.Trim().Length > 512)
        {
            throw new ArgumentException("Server is required and must be 512 characters or fewer.", nameof(settings.Server));
        }

        if (string.IsNullOrWhiteSpace(settings.Database) || settings.Database.Trim().Length > 128)
        {
            throw new ArgumentException("Database is required and must be 128 characters or fewer.", nameof(settings.Database));
        }

        if (!Enum.IsDefined(settings.AuthenticationType))
        {
            throw new ArgumentException("Authentication type is invalid.", nameof(settings.AuthenticationType));
        }

        if (settings.AuthenticationType == SqlServerAuthenticationType.SqlPassword)
        {
            if (string.IsNullOrWhiteSpace(settings.UserName) || settings.UserName.Trim().Length > 256)
            {
                throw new ArgumentException("A SQL Server username is required.", nameof(settings.UserName));
            }

            if ((passwordRequired && string.IsNullOrEmpty(settings.Password))
                || settings.Password is { Length: > 1024 })
            {
                throw new ArgumentException("A SQL Server password is required and must be 1024 characters or fewer.", nameof(settings.Password));
            }
        }
    }
}

public sealed record UpdateSqlServerConnectionCommand(
    Guid Id,
    SqlServerConnectionSettings Settings,
    bool IsActive) : IRequest<SqlServerConnectionDto?>;

public sealed class UpdateSqlServerConnectionCommandHandler(
    ISqlServerConnectionRepository repository)
    : IRequestHandler<UpdateSqlServerConnectionCommand, SqlServerConnectionDto?>
{
    public async Task<SqlServerConnectionDto?> Handle(
        UpdateSqlServerConnectionCommand request,
        CancellationToken cancellationToken)
    {
        CreateSqlServerConnectionCommandHandler.Validate(request.Settings, passwordRequired: false);
        var existing = await repository.GetAllAsync(cancellationToken);
        if (existing.Any(connection =>
                connection.Id != request.Id
                && string.Equals(connection.Name, request.Settings.Name.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            throw new ArgumentException("A connection with this name already exists.", nameof(request.Settings.Name));
        }

        return await repository.UpdateAsync(
            request.Id,
            request.Settings,
            request.IsActive,
            cancellationToken);
    }
}

public sealed record SetSqlServerConnectionActiveCommand(Guid Id, bool IsActive) : IRequest<bool>;

public sealed class SetSqlServerConnectionActiveCommandHandler(
    ISqlServerConnectionRepository repository)
    : IRequestHandler<SetSqlServerConnectionActiveCommand, bool>
{
    public Task<bool> Handle(
        SetSqlServerConnectionActiveCommand request,
        CancellationToken cancellationToken) =>
        repository.SetActiveAsync(request.Id, request.IsActive, cancellationToken);
}

public sealed record TestSqlServerConnectionCommand(
    SqlServerConnectionSettings Settings) : IRequest;

public sealed class TestSqlServerConnectionCommandHandler(
    ISqlServerConnectionTester tester)
    : IRequestHandler<TestSqlServerConnectionCommand>
{
    public async Task Handle(
        TestSqlServerConnectionCommand request,
        CancellationToken cancellationToken)
    {
        CreateSqlServerConnectionCommandHandler.Validate(request.Settings, passwordRequired: true);
        await tester.TestAsync(request.Settings, cancellationToken);
    }
}
