using Data.Dashboard.Application;
using MediatR;

namespace Data.Dashboard.Queries;

public sealed record GetVisualQuerySchemaQuery(
    Guid ConnectionId) : IRequest<IReadOnlyList<VisualQuerySchemaTableDto>>;

public sealed class GetVisualQuerySchemaQueryHandler(
    IVisualQueryRepository repository)
    : IRequestHandler<GetVisualQuerySchemaQuery, IReadOnlyList<VisualQuerySchemaTableDto>>
{
    public Task<IReadOnlyList<VisualQuerySchemaTableDto>> Handle(
        GetVisualQuerySchemaQuery request,
        CancellationToken cancellationToken) =>
        repository.GetSchemaAsync(request.ConnectionId, cancellationToken);
}

public sealed record PreviewVisualQueryQuery(
    VisualQueryDefinition Definition) : IRequest<VisualQueryPreviewDto>;

public sealed class PreviewVisualQueryQueryHandler(
    IVisualQueryRepository repository)
    : IRequestHandler<PreviewVisualQueryQuery, VisualQueryPreviewDto>
{
    public Task<VisualQueryPreviewDto> Handle(
        PreviewVisualQueryQuery request,
        CancellationToken cancellationToken) =>
        repository.PreviewAsync(request.Definition, cancellationToken);
}

public sealed record GetSavedQueriesQuery(
    Guid? ConnectionId) : IRequest<IReadOnlyList<SavedQueryDto>>;

public sealed class GetSavedQueriesQueryHandler(
    ISavedQueryRepository repository)
    : IRequestHandler<GetSavedQueriesQuery, IReadOnlyList<SavedQueryDto>>
{
    public Task<IReadOnlyList<SavedQueryDto>> Handle(
        GetSavedQueriesQuery request,
        CancellationToken cancellationToken) =>
        repository.GetAllAsync(request.ConnectionId, cancellationToken);
}

public sealed record GetSavedQueryQuery(Guid Id) : IRequest<SavedQueryDto?>;

public sealed class GetSavedQueryQueryHandler(
    ISavedQueryRepository repository)
    : IRequestHandler<GetSavedQueryQuery, SavedQueryDto?>
{
    public Task<SavedQueryDto?> Handle(
        GetSavedQueryQuery request,
        CancellationToken cancellationToken) =>
        repository.GetAsync(request.Id, cancellationToken);
}
