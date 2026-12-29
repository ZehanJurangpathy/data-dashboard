using Data.Dashboard.Application;
using MediatR;

namespace Data.Dashboard.Queries;

public sealed record GetAuditEventsQuery(
    string? Action,
    string? Outcome,
    DateTimeOffset? FromUtc,
    DateTimeOffset? ToUtc,
    int Page = 1,
    int PageSize = 50) : IRequest<AuditEventPage>;

public sealed class GetAuditEventsQueryHandler(IAuditEventRepository repository)
    : IRequestHandler<GetAuditEventsQuery, AuditEventPage>
{
    public Task<AuditEventPage> Handle(
        GetAuditEventsQuery request,
        CancellationToken cancellationToken)
    {
        if (request.Page < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(request.Page), "Page must be greater than zero.");
        }

        if (request.PageSize is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(request.PageSize), "Page size must be between 1 and 100.");
        }

        if (request.Page > int.MaxValue / request.PageSize)
        {
            throw new ArgumentOutOfRangeException(nameof(request.Page), "Page is too large.");
        }

        if (request.FromUtc is { } fromUtc && request.ToUtc is { } toUtc && fromUtc > toUtc)
        {
            throw new ArgumentException("The start time must be earlier than the end time.");
        }

        return repository.GetPageAsync(
            new AuditEventFilter(
                request.Action,
                request.Outcome,
                request.FromUtc,
                request.ToUtc,
                request.Page,
                request.PageSize),
            cancellationToken);
    }
}
