using Data.Dashboard.Api;
using Data.Dashboard.Application;
using Data.Dashboard.Queries;
using MediatR;

namespace Data.Dashboard.Api.Endpoints.Audit;

public static class AuditEventEndpoints
{
    public static IEndpointRouteBuilder MapAuditEventEndpoints(this IEndpointRouteBuilder app)
    {
        var audit = app.MapGroup("/api/audit")
            .WithTags("Audit")
            .RequireAuthorization("AdminAccess");

        audit.MapGet("/", async (
            string? action,
            string? outcome,
            DateTimeOffset? fromUtc,
            DateTimeOffset? toUtc,
            int? page,
            int? pageSize,
            ISender sender,
            IAuditEventRepository auditEvents,
            HttpContext context,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var result = await sender.Send(
                    new GetAuditEventsQuery(
                        action,
                        outcome,
                        fromUtc,
                        toUtc,
                        page ?? 1,
                        pageSize ?? 50),
                    cancellationToken);
                await AuditEventRecorder.RecordAsync(
                    auditEvents,
                    context,
                    "audit.list",
                    "Succeeded",
                    "AuditEvent",
                    null,
                    new
                    {
                        action,
                        outcome,
                        fromUtc,
                        toUtc,
                        page = page ?? 1,
                        pageSize = pageSize ?? 50
                    },
                    cancellationToken);
                return Results.Ok(result);
            }
            catch (ArgumentException exception)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    [exception.ParamName ?? "filter"] = [exception.Message]
                });
            }
        });

        return app;
    }
}
