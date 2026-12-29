namespace Data.Dashboard.Domain;

public sealed class AuditEvent
{
    public Guid Id { get; set; }
    public Guid? ActorId { get; set; }
    public string? Actor { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? TargetType { get; set; }
    public string? TargetId { get; set; }
    public DateTimeOffset OccurredAtUtc { get; set; }
    public string Outcome { get; set; } = string.Empty;
    public string? MetadataJson { get; set; }
    public string? SourceIpAddress { get; set; }
    public string? CorrelationId { get; set; }
}
