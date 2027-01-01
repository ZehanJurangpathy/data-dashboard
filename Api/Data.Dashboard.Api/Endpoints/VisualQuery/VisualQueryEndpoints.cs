using System.Security.Claims;
using Data.Dashboard.Api;
using Data.Dashboard.Application;
using Data.Dashboard.Commands;
using Data.Dashboard.Queries;
using MediatR;
using Microsoft.Data.SqlClient;

namespace Data.Dashboard.Api.Endpoints.VisualQuery;

public static class VisualQueryEndpoints
{
    public static IEndpointRouteBuilder MapVisualQueryEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/query-builder")
            .WithTags("Visual Query Builder")
            .RequireAuthorization("ConnectionUseAccess");

        group.MapGet("/connections/{connectionId:guid}/schema", async (
            Guid connectionId,
            ISender sender,
            IAuditEventRepository auditEvents,
            HttpContext context,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var schema = await sender.Send(
                    new GetVisualQuerySchemaQuery(connectionId),
                    cancellationToken);
                await AuditEventRecorder.RecordAsync(
                    auditEvents, context, "query-builder.schema", "Succeeded",
                    "Connection", connectionId.ToString(), new { tableCount = schema.Count },
                    cancellationToken);
                return Results.Ok(schema);
            }
            catch (InvalidOperationException)
            {
                await AuditEventRecorder.RecordAsync(
                    auditEvents, context, "query-builder.schema", "Failed",
                    "Connection", connectionId.ToString(), null, cancellationToken);
                return Results.BadRequest(new { message = "The SQL Server connection is unavailable." });
            }
            catch (SqlException exception)
            {
                loggerFactory.CreateLogger("VisualQuerySchema")
                    .LogWarning(
                        exception,
                        "Could not read SQL Server schema for connection {ConnectionId}. SQL error {SqlErrorNumber}.",
                        connectionId,
                        exception.Number);
                await AuditEventRecorder.RecordAsync(
                    auditEvents, context, "query-builder.schema", "Failed",
                    "Connection", connectionId.ToString(), null, cancellationToken);
                return Results.Problem(
                    "The SQL Server schema could not be read.",
                    statusCode: StatusCodes.Status400BadRequest);
            }
        });

        group.MapPost("/preview", async (
            VisualQueryDefinition definition,
            ISender sender,
            IAuditEventRepository auditEvents,
            HttpContext context,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var preview = await sender.Send(
                    new PreviewVisualQueryQuery(WithLimit(definition)),
                    cancellationToken);
                await AuditEventRecorder.RecordAsync(
                    auditEvents, context, "query-builder.preview", "Succeeded",
                    "Connection", definition.ConnectionId.ToString(),
                    new { preview.RowCount, preview.Truncated },
                    cancellationToken);
                return Results.Ok(preview);
            }
            catch (ArgumentException exception)
            {
                await AuditEventRecorder.RecordAsync(
                    auditEvents, context, "query-builder.preview", "Failed",
                    "Connection", definition.ConnectionId.ToString(), null, cancellationToken);
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    [exception.ParamName ?? "definition"] = [exception.Message]
                });
            }
            catch (InvalidOperationException)
            {
                await AuditEventRecorder.RecordAsync(
                    auditEvents, context, "query-builder.preview", "Failed",
                    "Connection", definition.ConnectionId.ToString(), null, cancellationToken);
                return Results.BadRequest(new { message = "The SQL Server connection is unavailable." });
            }
            catch (SqlException)
            {
                await AuditEventRecorder.RecordAsync(
                    auditEvents, context, "query-builder.preview", "Failed",
                    "Connection", definition.ConnectionId.ToString(), null, cancellationToken);
                return Results.Problem(
                    "The query could not be executed.",
                    statusCode: StatusCodes.Status400BadRequest);
            }
        });

        group.MapGet("/queries", async (
            Guid? connectionId,
            ISender sender,
            CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(
                new GetSavedQueriesQuery(connectionId),
                cancellationToken)));

        group.MapGet("/queries/{id:guid}", async (
            Guid id,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var query = await sender.Send(new GetSavedQueryQuery(id), cancellationToken);
            return query is null ? Results.NotFound() : Results.Ok(query);
        });

        group.MapPost("/queries", async (
            SaveVisualQueryRequest request,
            ISender sender,
            IAuditEventRepository auditEvents,
            HttpContext context,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var userId = GetUserId(context);
                var saved = await sender.Send(
                    new CreateSavedQueryCommand(
                        request.Name,
                        WithLimit(request.Definition),
                        userId),
                    cancellationToken);
                await AuditEventRecorder.RecordAsync(
                    auditEvents, context, "query-builder.save", "Succeeded",
                    "SavedQuery", saved.Id.ToString(),
                    new { saved.Name, saved.ConnectionId },
                    cancellationToken);
                return Results.Created($"/api/query-builder/queries/{saved.Id}", saved);
            }
            catch (ArgumentException exception)
            {
                await AuditEventRecorder.RecordAsync(
                    auditEvents, context, "query-builder.save", "Failed",
                    "SavedQuery", null, null, cancellationToken);
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    [exception.ParamName ?? "request"] = [exception.Message]
                });
            }
        });

        group.MapPut("/queries/{id:guid}", async (
            Guid id,
            SaveVisualQueryRequest request,
            ISender sender,
            IAuditEventRepository auditEvents,
            HttpContext context,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var saved = await sender.Send(
                    new UpdateSavedQueryCommand(
                        id,
                        request.Name,
                        WithLimit(request.Definition)),
                    cancellationToken);
                await AuditEventRecorder.RecordAsync(
                    auditEvents, context, "query-builder.update",
                    saved is null ? "Failed" : "Succeeded",
                    "SavedQuery", id.ToString(),
                    saved is null ? null : new { saved.Name, saved.ConnectionId },
                    cancellationToken);
                return saved is null ? Results.NotFound() : Results.Ok(saved);
            }
            catch (ArgumentException exception)
            {
                await AuditEventRecorder.RecordAsync(
                    auditEvents, context, "query-builder.update", "Failed",
                    "SavedQuery", id.ToString(), null, cancellationToken);
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    [exception.ParamName ?? "request"] = [exception.Message]
                });
            }
        });

        group.MapDelete("/queries/{id:guid}", async (
            Guid id,
            ISender sender,
            IAuditEventRepository auditEvents,
            HttpContext context,
            CancellationToken cancellationToken) =>
        {
            var deleted = await sender.Send(
                new DeleteSavedQueryCommand(id),
                cancellationToken);
            await AuditEventRecorder.RecordAsync(
                auditEvents, context, "query-builder.delete",
                deleted ? "Succeeded" : "Failed",
                "SavedQuery", id.ToString(), null, cancellationToken);
            return deleted ? Results.NoContent() : Results.NotFound();
        });

        group.MapPost("/queries/{id:guid}/preview", async (
            Guid id,
            ISender sender,
            IAuditEventRepository auditEvents,
            HttpContext context,
            CancellationToken cancellationToken) =>
        {
            var saved = await sender.Send(new GetSavedQueryQuery(id), cancellationToken);
            if (saved is null)
            {
                await AuditEventRecorder.RecordAsync(
                    auditEvents, context, "query-builder.saved-preview", "Failed",
                    "SavedQuery", id.ToString(), null, cancellationToken);
                return Results.NotFound();
            }

            try
            {
                var preview = await sender.Send(
                    new PreviewVisualQueryQuery(WithLimit(saved.Definition)),
                    cancellationToken);
                await AuditEventRecorder.RecordAsync(
                    auditEvents, context, "query-builder.saved-preview", "Succeeded",
                    "SavedQuery", id.ToString(),
                    new { preview.RowCount, preview.Truncated },
                    cancellationToken);
                return Results.Ok(preview);
            }
            catch (Exception exception) when (
                exception is InvalidOperationException or SqlException)
            {
                await AuditEventRecorder.RecordAsync(
                    auditEvents, context, "query-builder.saved-preview", "Failed",
                    "SavedQuery", id.ToString(), null, cancellationToken);
                return Results.Problem(
                    "The saved query could not be executed.",
                    statusCode: StatusCodes.Status400BadRequest);
            }
        });

        return app;
    }

    private static VisualQueryDefinition WithLimit(VisualQueryDefinition definition) =>
        definition with
        {
            Limit = Math.Clamp(definition.Limit, 1, VisualQueryLimits.MaximumPreviewRows)
        };

    private static Guid GetUserId(HttpContext context)
    {
        var value = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId)
            ? userId
            : Guid.Empty;
    }
}
