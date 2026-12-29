namespace Data.Dashboard.Application;

public sealed record AuditEventDto(
    Guid Id,
    Guid? ActorId,
    string? Actor,
    string Action,
    string? TargetType,
    string? TargetId,
    DateTimeOffset OccurredAtUtc,
    string Outcome,
    string? MetadataJson,
    string? SourceIpAddress,
    string? CorrelationId);

public sealed record AuditEventFilter(
    string? Action,
    string? Outcome,
    DateTimeOffset? FromUtc,
    DateTimeOffset? ToUtc,
    int Page,
    int PageSize);

public sealed record AuditEventPage(
    IReadOnlyList<AuditEventDto> Items,
    int Page,
    int PageSize,
    int TotalCount);

public interface IAuditEventRepository
{
    Task RecordAsync(Data.Dashboard.Domain.AuditEvent auditEvent, CancellationToken cancellationToken);
    Task<AuditEventPage> GetPageAsync(AuditEventFilter filter, CancellationToken cancellationToken);
}
