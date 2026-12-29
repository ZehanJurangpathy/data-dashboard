using System.Security.Claims;
using System.Text.Json;
using Data.Dashboard.Application;
using Data.Dashboard.Domain;

namespace Data.Dashboard.Api;

public static class AuditEventRecorder
{
    public static Task RecordAsync(
        IAuditEventRepository repository,
        HttpContext context,
        string action,
        string outcome,
        string? targetType,
        string? targetId,
        object? metadata,
        CancellationToken cancellationToken,
        Guid? actorIdOverride = null,
        string? actorOverride = null)
    {
        var claimActorId = Guid.TryParse(
            context.User.FindFirstValue(ClaimTypes.NameIdentifier),
            out var parsedActorId)
            ? parsedActorId
            : (Guid?)null;
        var actorId = actorIdOverride ?? claimActorId;
        var claimActor = context.User.Identity?.IsAuthenticated == true
            ? context.User.FindFirstValue(ClaimTypes.Name)
                ?? context.User.FindFirstValue(ClaimTypes.Email)
            : null;
        var actor = actorOverride ?? claimActor;
        var metadataJson = metadata is null ? null : JsonSerializer.Serialize(metadata);
        if (metadataJson?.Length > 2000)
        {
            throw new InvalidOperationException("Audit metadata exceeds the configured storage limit.");
        }

        return repository.RecordAsync(
            new AuditEvent
            {
                ActorId = actorId,
                Actor = actor,
                Action = action,
                TargetType = targetType,
                TargetId = targetId,
                Outcome = outcome,
                MetadataJson = metadataJson,
                SourceIpAddress = context.Connection.RemoteIpAddress?.ToString(),
                CorrelationId = context.TraceIdentifier
            },
            cancellationToken);
    }
}
