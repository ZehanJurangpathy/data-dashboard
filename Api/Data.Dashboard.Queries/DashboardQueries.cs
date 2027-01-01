using Data.Dashboard.Application;
using MediatR;

namespace Data.Dashboard.Queries;

public sealed record GetDashboardsQuery(
    Guid CallerUserId,
    bool IsAdmin) : IRequest<IReadOnlyList<DashboardDto>>;

public sealed class GetDashboardsQueryHandler(
    IDashboardRepository repository)
    : IRequestHandler<GetDashboardsQuery, IReadOnlyList<DashboardDto>>
{
    public Task<IReadOnlyList<DashboardDto>> Handle(
        GetDashboardsQuery request,
        CancellationToken cancellationToken) =>
        repository.GetAllAsync(
            request.CallerUserId,
            request.IsAdmin,
            cancellationToken);
}

public sealed record GetDashboardQuery(
    Guid Id,
    Guid CallerUserId,
    bool IsAdmin) : IRequest<DashboardDto?>;

public sealed class GetDashboardQueryHandler(
    IDashboardRepository repository)
    : IRequestHandler<GetDashboardQuery, DashboardDto?>
{
    public Task<DashboardDto?> Handle(
        GetDashboardQuery request,
        CancellationToken cancellationToken) =>
        repository.GetAsync(
            request.Id,
            request.CallerUserId,
            request.IsAdmin,
            cancellationToken);
}

public sealed record GetDashboardComponentDataQuery(
    Guid DashboardId,
    Guid ComponentId,
    Guid CallerUserId,
    bool IsAdmin) : IRequest<DashboardComponentDataDto?>;

public sealed class GetDashboardComponentDataQueryHandler(
    IDashboardRepository repository)
    : IRequestHandler<GetDashboardComponentDataQuery, DashboardComponentDataDto?>
{
    public Task<DashboardComponentDataDto?> Handle(
        GetDashboardComponentDataQuery request,
        CancellationToken cancellationToken) =>
        repository.GetComponentDataAsync(
            request.DashboardId,
            request.ComponentId,
            request.CallerUserId,
            request.IsAdmin,
            cancellationToken);
}
