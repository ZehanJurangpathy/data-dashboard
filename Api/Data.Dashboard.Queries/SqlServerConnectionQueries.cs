using Data.Dashboard.Application;
using MediatR;

namespace Data.Dashboard.Queries;

public sealed record GetSqlServerConnectionsQuery : IRequest<IReadOnlyList<SqlServerConnectionDto>>;

public sealed class GetSqlServerConnectionsQueryHandler(
    ISqlServerConnectionRepository repository)
    : IRequestHandler<GetSqlServerConnectionsQuery, IReadOnlyList<SqlServerConnectionDto>>
{
    public Task<IReadOnlyList<SqlServerConnectionDto>> Handle(
        GetSqlServerConnectionsQuery request,
        CancellationToken cancellationToken) =>
        repository.GetAllAsync(cancellationToken);
}
