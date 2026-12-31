using Data.Dashboard.Application;
using MediatR;

namespace Data.Dashboard.Commands;

public sealed record CreateSavedQueryCommand(
    string Name,
    VisualQueryDefinition Definition,
    Guid CreatedByUserId) : IRequest<SavedQueryDto>;

public sealed class CreateSavedQueryCommandHandler(
    ISavedQueryRepository repository)
    : IRequestHandler<CreateSavedQueryCommand, SavedQueryDto>
{
    public Task<SavedQueryDto> Handle(
        CreateSavedQueryCommand request,
        CancellationToken cancellationToken)
    {
        VisualQueryValidation.Validate(request.Name, request.Definition);
        return repository.CreateAsync(
            request.Name,
            request.Definition,
            request.CreatedByUserId,
            cancellationToken);
    }
}

public sealed record UpdateSavedQueryCommand(
    Guid Id,
    string Name,
    VisualQueryDefinition Definition) : IRequest<SavedQueryDto?>;

public sealed class UpdateSavedQueryCommandHandler(
    ISavedQueryRepository repository)
    : IRequestHandler<UpdateSavedQueryCommand, SavedQueryDto?>
{
    public Task<SavedQueryDto?> Handle(
        UpdateSavedQueryCommand request,
        CancellationToken cancellationToken)
    {
        VisualQueryValidation.Validate(request.Name, request.Definition);
        return repository.UpdateAsync(
            request.Id,
            request.Name,
            request.Definition,
            cancellationToken);
    }
}

public sealed record DeleteSavedQueryCommand(Guid Id) : IRequest<bool>;

public sealed class DeleteSavedQueryCommandHandler(
    ISavedQueryRepository repository)
    : IRequestHandler<DeleteSavedQueryCommand, bool>
{
    public Task<bool> Handle(
        DeleteSavedQueryCommand request,
        CancellationToken cancellationToken) =>
        repository.DeleteAsync(request.Id, cancellationToken);
}

internal static class VisualQueryValidation
{
    public static void Validate(string name, VisualQueryDefinition definition)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 200)
        {
            throw new ArgumentException(
                "Query name is required and must be 200 characters or fewer.",
                nameof(name));
        }
        if (definition.ConnectionId == Guid.Empty)
        {
            throw new ArgumentException("A SQL Server connection is required.", nameof(definition));
        }
        if (definition.Columns.Count == 0)
        {
            throw new ArgumentException("At least one output column is required.", nameof(definition));
        }
        if (definition.Limit < 1)
        {
            throw new ArgumentException("Query limit must be at least 1.", nameof(definition));
        }
    }
}
