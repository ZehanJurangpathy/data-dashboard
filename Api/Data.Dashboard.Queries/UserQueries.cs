using Data.Dashboard.Application;
using MediatR;

namespace Data.Dashboard.Queries;

public sealed record GetUsersQuery : IRequest<IReadOnlyList<ApplicationUserDto>>;

public sealed class GetUsersQueryHandler(IApplicationUserRepository repository)
    : IRequestHandler<GetUsersQuery, IReadOnlyList<ApplicationUserDto>>
{
    public Task<IReadOnlyList<ApplicationUserDto>> Handle(
        GetUsersQuery request,
        CancellationToken cancellationToken) =>
        repository.GetUsersAsync(cancellationToken);
}

public sealed record GetUserQuery(Guid Id) : IRequest<ApplicationUserDto?>;

public sealed class GetUserQueryHandler(IApplicationUserRepository repository)
    : IRequestHandler<GetUserQuery, ApplicationUserDto?>
{
    public Task<ApplicationUserDto?> Handle(GetUserQuery request, CancellationToken cancellationToken) =>
        repository.GetUserAsync(request.Id, cancellationToken);
}
