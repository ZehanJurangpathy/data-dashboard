using Data.Dashboard.Application;
using Data.Dashboard.Domain;
using Microsoft.EntityFrameworkCore;

namespace Data.Dashboard.Repositories;

public sealed class AuditEventRepository(
    DataDashboardDbContext dbContext,
    TimeProvider timeProvider) : IAuditEventRepository
{
    public async Task RecordAsync(AuditEvent auditEvent, CancellationToken cancellationToken)
    {
        auditEvent.Id = auditEvent.Id == Guid.Empty ? Guid.NewGuid() : auditEvent.Id;
        auditEvent.OccurredAtUtc = auditEvent.OccurredAtUtc == default
            ? timeProvider.GetUtcNow()
            : auditEvent.OccurredAtUtc;
        dbContext.AuditEvents.Add(auditEvent);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<AuditEventPage> GetPageAsync(
        AuditEventFilter filter,
        CancellationToken cancellationToken)
    {
        var events = dbContext.AuditEvents.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(filter.Action))
        {
            events = events.Where(auditEvent => auditEvent.Action == filter.Action);
        }

        if (!string.IsNullOrWhiteSpace(filter.Outcome))
        {
            events = events.Where(auditEvent => auditEvent.Outcome == filter.Outcome);
        }

        if (filter.FromUtc is { } fromUtc)
        {
            events = events.Where(auditEvent => auditEvent.OccurredAtUtc >= fromUtc);
        }

        if (filter.ToUtc is { } toUtc)
        {
            events = events.Where(auditEvent => auditEvent.OccurredAtUtc <= toUtc);
        }

        var totalCount = await events.CountAsync(cancellationToken);
        var items = await events
            .OrderByDescending(auditEvent => auditEvent.OccurredAtUtc)
            .ThenByDescending(auditEvent => auditEvent.Id)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(auditEvent => new AuditEventDto(
                auditEvent.Id,
                auditEvent.ActorId,
                auditEvent.Actor,
                auditEvent.Action,
                auditEvent.TargetType,
                auditEvent.TargetId,
                auditEvent.OccurredAtUtc,
                auditEvent.Outcome,
                auditEvent.MetadataJson,
                auditEvent.SourceIpAddress,
                auditEvent.CorrelationId))
            .ToListAsync(cancellationToken);

        return new AuditEventPage(items, filter.Page, filter.PageSize, totalCount);
    }
}
