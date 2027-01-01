using Data.Dashboard.Application;
using MediatR;

namespace Data.Dashboard.Commands;

public sealed record CreateDashboardCommand(
    string Name,
    IReadOnlyList<DashboardComponentRequest> Components,
    IReadOnlyList<DashboardShareRequest> Shares,
    Guid OwnerUserId) : IRequest<DashboardDto>;

public sealed class CreateDashboardCommandHandler(
    IDashboardRepository repository)
    : IRequestHandler<CreateDashboardCommand, DashboardDto>
{
    public Task<DashboardDto> Handle(
        CreateDashboardCommand request,
        CancellationToken cancellationToken) =>
        repository.CreateAsync(
            request.Name,
            request.Components,
            request.Shares,
            request.OwnerUserId,
            cancellationToken);
}

public sealed record UpdateDashboardCommand(
    Guid Id,
    string Name,
    IReadOnlyList<DashboardComponentRequest> Components,
    IReadOnlyList<DashboardShareRequest> Shares,
    Guid CallerUserId,
    bool IsAdmin) : IRequest<DashboardDto?>;

public sealed class UpdateDashboardCommandHandler(
    IDashboardRepository repository)
    : IRequestHandler<UpdateDashboardCommand, DashboardDto?>
{
    public Task<DashboardDto?> Handle(
        UpdateDashboardCommand request,
        CancellationToken cancellationToken) =>
        repository.UpdateAsync(
            request.Id,
            request.Name,
            request.Components,
            request.Shares,
            request.CallerUserId,
            request.IsAdmin,
            cancellationToken);
}

public sealed record DeleteDashboardCommand(
    Guid Id,
    Guid CallerUserId,
    bool IsAdmin) : IRequest<bool>;

public sealed class DeleteDashboardCommandHandler(
    IDashboardRepository repository)
    : IRequestHandler<DeleteDashboardCommand, bool>
{
    public Task<bool> Handle(
        DeleteDashboardCommand request,
        CancellationToken cancellationToken) =>
        repository.DeleteAsync(
            request.Id,
            request.CallerUserId,
            request.IsAdmin,
            cancellationToken);
}

public sealed record SetDashboardShareCommand(
    Guid Id,
    Guid UserId,
    bool CanEdit,
    Guid CallerUserId,
    bool IsAdmin) : IRequest<DashboardDto?>;

public sealed class SetDashboardShareCommandHandler(
    IDashboardRepository repository)
    : IRequestHandler<SetDashboardShareCommand, DashboardDto?>
{
    public Task<DashboardDto?> Handle(
        SetDashboardShareCommand request,
        CancellationToken cancellationToken) =>
        repository.SetShareAsync(
            request.Id,
            request.UserId,
            request.CanEdit,
            request.CallerUserId,
            request.IsAdmin,
            cancellationToken);
}

public sealed record RevokeDashboardShareCommand(
    Guid Id,
    Guid UserId,
    Guid CallerUserId,
    bool IsAdmin) : IRequest<DashboardDto?>;

public sealed class RevokeDashboardShareCommandHandler(
    IDashboardRepository repository)
    : IRequestHandler<RevokeDashboardShareCommand, DashboardDto?>
{
    public Task<DashboardDto?> Handle(
        RevokeDashboardShareCommand request,
        CancellationToken cancellationToken) =>
        repository.RevokeShareAsync(
            request.Id,
            request.UserId,
            request.CallerUserId,
            request.IsAdmin,
            cancellationToken);
}
