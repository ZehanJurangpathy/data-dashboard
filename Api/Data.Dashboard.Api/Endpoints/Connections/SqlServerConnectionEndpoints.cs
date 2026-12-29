using System.Net;
using Data.Dashboard.Api;
using Data.Dashboard.Application;
using Data.Dashboard.Commands;
using Data.Dashboard.Domain;
using Data.Dashboard.Queries;
using MediatR;
using Microsoft.Data.SqlClient;

namespace Data.Dashboard.Api.Endpoints.Connections;

public static class SqlServerConnectionEndpoints
{
    public static IEndpointRouteBuilder MapSqlServerConnectionEndpoints(
        this IEndpointRouteBuilder app)
    {
        var adminConnections = app.MapGroup("/api/connections")
            .WithTags("SQL Server connections")
            .RequireAuthorization("AdminAccess");

        adminConnections.MapGet("/", async (
            ISender sender,
            IAuditEventRepository auditEvents,
            HttpContext context,
            CancellationToken cancellationToken) =>
        {
            var connections = await sender.Send(new GetSqlServerConnectionsQuery(), cancellationToken);
            await AuditEventRecorder.RecordAsync(
                auditEvents, context, "connections.list", "Succeeded", "Connection", null, null, cancellationToken);
            return Results.Ok(connections);
        });

        adminConnections.MapPost("/", async (
            SqlServerConnectionRequest request,
            ISender sender,
            IAuditEventRepository auditEvents,
            HttpContext context,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var connection = await sender.Send(
                    new CreateSqlServerConnectionCommand(ToSettings(request)),
                    cancellationToken);
                await AuditEventRecorder.RecordAsync(
                    auditEvents,
                    context,
                    "connections.create",
                    "Succeeded",
                    "Connection",
                    connection.Id.ToString(),
                    new { connection.AuthenticationType },
                    cancellationToken);
                return Results.Created($"/api/connections/{connection.Id}", connection);
            }
            catch (ArgumentException exception)
            {
                await AuditEventRecorder.RecordAsync(
                    auditEvents,
                    context,
                    "connections.create",
                    "Failed",
                    "Connection",
                    null,
                    new { request.Name },
                    cancellationToken);
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    [exception.ParamName ?? "request"] = [exception.Message]
                });
            }
        });

        adminConnections.MapPut("/{id:guid}", async (
            Guid id,
            SqlServerConnectionRequest request,
            ISender sender,
            IAuditEventRepository auditEvents,
            HttpContext context,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var connection = await sender.Send(
                    new UpdateSqlServerConnectionCommand(id, ToSettings(request), request.IsActive),
                    cancellationToken);
                await AuditEventRecorder.RecordAsync(
                    auditEvents,
                    context,
                    "connections.update",
                    connection is null ? "Failed" : "Succeeded",
                    "Connection",
                    id.ToString(),
                    connection is null
                        ? new { request.Name, request.AuthenticationType }
                        : new { connection.Name, connection.AuthenticationType, connection.IsActive },
                    cancellationToken);
                return connection is null ? Results.NotFound() : Results.Ok(connection);
            }
            catch (ArgumentException exception)
            {
                await AuditEventRecorder.RecordAsync(
                    auditEvents,
                    context,
                    "connections.update",
                    "Failed",
                    "Connection",
                    id.ToString(),
                    null,
                    cancellationToken);
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    [exception.ParamName ?? "request"] = [exception.Message]
                });
            }
        });

        adminConnections.MapPatch("/{id:guid}/status", async (
            Guid id,
            SetSqlServerConnectionStatusRequest request,
            ISender sender,
            IAuditEventRepository auditEvents,
            HttpContext context,
            CancellationToken cancellationToken) =>
        {
            var updated = await sender.Send(
                new SetSqlServerConnectionActiveCommand(id, request.IsActive),
                cancellationToken);
            await AuditEventRecorder.RecordAsync(
                auditEvents,
                context,
                request.IsActive ? "connections.enable" : "connections.archive",
                updated ? "Succeeded" : "Failed",
                "Connection",
                id.ToString(),
                updated ? new { request.IsActive } : null,
                cancellationToken);
            return updated ? Results.NoContent() : Results.NotFound();
        });

        adminConnections.MapPost("/test", async (
            TestSqlServerConnectionRequest request,
            ISender sender,
            IAuditEventRepository auditEvents,
            HttpContext context,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken) =>
        {
            var settings = ToSettings(request);
            try
            {
                await sender.Send(new TestSqlServerConnectionCommand(settings), cancellationToken);
                await AuditEventRecorder.RecordAsync(
                    auditEvents,
                    context,
                    "connections.test",
                    "Succeeded",
                    "Connection",
                    null,
                    new { request.Name, request.Server, request.Database, request.AuthenticationType },
                    cancellationToken);
                return Results.Ok(new { succeeded = true, message = "Connection succeeded." });
            }
            catch (ArgumentException exception)
            {
                await AuditEventRecorder.RecordAsync(
                    auditEvents,
                    context,
                    "connections.test",
                    "Failed",
                    "Connection",
                    null,
                    new { request.Name, request.Server, request.Database, request.AuthenticationType },
                    cancellationToken);
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    [exception.ParamName ?? "request"] = [exception.Message]
                });
            }
            catch (SqlException exception)
            {
                loggerFactory.CreateLogger("SqlServerConnectionTest")
                    .LogWarning(exception, "SQL Server connection test failed.");
                await AuditEventRecorder.RecordAsync(
                    auditEvents,
                    context,
                    "connections.test",
                    "Failed",
                    "Connection",
                    null,
                    new { request.Name, request.Server, request.Database, request.AuthenticationType },
                    cancellationToken);
                return Results.Problem(
                    "Connection failed. Verify the server, database, TLS settings, and read-only login credentials.",
                    statusCode: (int)HttpStatusCode.BadRequest);
            }
        });

        app.MapGet("/api/connections/available", async (
            ISender sender,
            IAuditEventRepository auditEvents,
            HttpContext context,
            CancellationToken cancellationToken) =>
        {
            var connections = await sender.Send(new GetSqlServerConnectionsQuery(), cancellationToken);
            var available = connections
                .Where(connection => connection.IsActive)
                .Select(connection => new SqlServerConnectionOption(connection.Id, connection.Name))
                .ToArray();
            await AuditEventRecorder.RecordAsync(
                auditEvents,
                context,
                "connections.available-list",
                "Succeeded",
                "Connection",
                null,
                new { count = available.Length },
                cancellationToken);
            return Results.Ok(available);
        }).WithTags("SQL Server connections").RequireAuthorization("ConnectionUseAccess");

        return app;
    }

    private static SqlServerConnectionSettings ToSettings(SqlServerConnectionRequest request) =>
        new(
            request.Name,
            request.Server,
            request.Database,
            request.AuthenticationType,
            request.UserName,
            request.Password);

    private static SqlServerConnectionSettings ToSettings(TestSqlServerConnectionRequest request) =>
        new(
            request.Name,
            request.Server,
            request.Database,
            request.AuthenticationType,
            request.UserName,
            request.Password);
}
