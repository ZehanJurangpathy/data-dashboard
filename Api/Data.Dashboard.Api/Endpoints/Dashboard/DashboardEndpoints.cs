using System.Security.Claims;
using Data.Dashboard.Application;
using Data.Dashboard.Commands;
using Data.Dashboard.Queries;
using MediatR;
using Microsoft.Data.SqlClient;

namespace Data.Dashboard.Api.Endpoints.Dashboard;

public static class DashboardEndpoints
{
    public static IEndpointRouteBuilder MapDashboardEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/dashboards")
            .WithTags("Dashboards");

        group.MapGet("/", async (
            ISender sender,
            HttpContext context,
            CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(
                new GetDashboardsQuery(GetUserId(context), IsAdmin(context)),
                cancellationToken)));

        group.MapGet("/{id:guid}", async (
            Guid id,
            ISender sender,
            HttpContext context,
            CancellationToken cancellationToken) =>
        {
            var dashboard = await sender.Send(
                new GetDashboardQuery(id, GetUserId(context), IsAdmin(context)),
                cancellationToken);
            return dashboard is null ? Results.NotFound() : Results.Ok(dashboard);
        });

        var writeGroup = app.MapGroup("/api/dashboards")
            .RequireAuthorization("ConnectionUseAccess")
            .WithTags("Dashboards");

        writeGroup.MapPost("/", async (
            SaveDashboardRequest request,
            ISender sender,
            IAuditEventRepository auditEvents,
            HttpContext context,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var dashboard = await sender.Send(
                    new CreateDashboardCommand(
                        request.Name,
                        request.Components,
                        request.Shares,
                        GetUserId(context)),
                    cancellationToken);
                await AuditEventRecorder.RecordAsync(
                    auditEvents, context, "dashboard.create", "Succeeded",
                    "Dashboard", dashboard.Id.ToString(),
                    new { dashboard.Name, componentCount = dashboard.Components.Count, shareCount = dashboard.Shares.Count },
                    cancellationToken);
                return Results.Created($"/api/dashboards/{dashboard.Id}", dashboard);
            }
            catch (ArgumentException exception)
            {
                await AuditEventRecorder.RecordAsync(
                    auditEvents, context, "dashboard.create", "Failed",
                    "Dashboard", null, null, cancellationToken);
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    [exception.ParamName ?? "request"] = [exception.Message]
                });
            }
        });

        writeGroup.MapPut("/{id:guid}", async (
            Guid id,
            SaveDashboardRequest request,
            ISender sender,
            IAuditEventRepository auditEvents,
            HttpContext context,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var dashboard = await sender.Send(
                    new UpdateDashboardCommand(
                        id,
                        request.Name,
                        request.Components,
                        request.Shares,
                        GetUserId(context),
                        IsAdmin(context)),
                    cancellationToken);
                await AuditEventRecorder.RecordAsync(
                    auditEvents, context, "dashboard.update",
                    dashboard is null ? "Failed" : "Succeeded",
                    "Dashboard", id.ToString(),
                    dashboard is null ? null : new { dashboard.Name, componentCount = dashboard.Components.Count },
                    cancellationToken);
                return dashboard is null ? Results.NotFound() : Results.Ok(dashboard);
            }
            catch (ArgumentException exception)
            {
                await AuditEventRecorder.RecordAsync(
                    auditEvents, context, "dashboard.update", "Failed",
                    "Dashboard", id.ToString(), null, cancellationToken);
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    [exception.ParamName ?? "request"] = [exception.Message]
                });
            }
        });

        writeGroup.MapDelete("/{id:guid}", async (
            Guid id,
            ISender sender,
            IAuditEventRepository auditEvents,
            HttpContext context,
            CancellationToken cancellationToken) =>
        {
            var deleted = await sender.Send(
                new DeleteDashboardCommand(id, GetUserId(context), IsAdmin(context)),
                cancellationToken);
            await AuditEventRecorder.RecordAsync(
                auditEvents, context, "dashboard.delete",
                deleted ? "Succeeded" : "Failed",
                "Dashboard", id.ToString(), null, cancellationToken);
            return deleted ? Results.NoContent() : Results.NotFound();
        });

        writeGroup.MapPut("/{id:guid}/shares/{userId:guid}", async (
            Guid id,
            Guid userId,
            DashboardShareRequest request,
            ISender sender,
            IAuditEventRepository auditEvents,
            HttpContext context,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var dashboard = await sender.Send(
                    new SetDashboardShareCommand(
                        id,
                        userId,
                        request.CanEdit,
                        GetUserId(context),
                        IsAdmin(context)),
                    cancellationToken);
                await AuditEventRecorder.RecordAsync(
                    auditEvents, context, "dashboard.share",
                    dashboard is null ? "Failed" : "Succeeded",
                    "Dashboard", id.ToString(),
                    dashboard is null ? null : new { sharedUserId = userId, request.CanEdit },
                    cancellationToken);
                return dashboard is null ? Results.NotFound() : Results.Ok(dashboard);
            }
            catch (ArgumentException exception)
            {
                await AuditEventRecorder.RecordAsync(
                    auditEvents, context, "dashboard.share", "Failed",
                    "Dashboard", id.ToString(), null, cancellationToken);
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    [exception.ParamName ?? "request"] = [exception.Message]
                });
            }
        });

        writeGroup.MapDelete("/{id:guid}/shares/{userId:guid}", async (
            Guid id,
            Guid userId,
            ISender sender,
            IAuditEventRepository auditEvents,
            HttpContext context,
            CancellationToken cancellationToken) =>
        {
            var dashboard = await sender.Send(
                new RevokeDashboardShareCommand(
                    id,
                    userId,
                    GetUserId(context),
                    IsAdmin(context)),
                cancellationToken);
            await AuditEventRecorder.RecordAsync(
                auditEvents, context, "dashboard.share.revoke",
                dashboard is null ? "Failed" : "Succeeded",
                "Dashboard", id.ToString(),
                dashboard is null ? null : new { sharedUserId = userId },
                cancellationToken);
            return dashboard is null ? Results.NotFound() : Results.Ok(dashboard);
        });

        writeGroup.MapPost("/{id:guid}/components/{componentId:guid}/data", async (
            Guid id,
            Guid componentId,
            ISender sender,
            IAuditEventRepository auditEvents,
            HttpContext context,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var data = await sender.Send(
                    new GetDashboardComponentDataQuery(
                        id,
                        componentId,
                        GetUserId(context),
                        IsAdmin(context)),
                    cancellationToken);
                await AuditEventRecorder.RecordAsync(
                    auditEvents, context, "dashboard.component.execute",
                    data is null ? "Failed" : "Succeeded",
                    "Dashboard", id.ToString(),
                    data is null ? null : new { componentId, data.RowCount, data.Truncated },
                    cancellationToken);
                return data is null ? Results.NotFound() : Results.Ok(data);
            }
            catch (Exception exception) when (
                exception is InvalidOperationException or SqlException)
            {
                await AuditEventRecorder.RecordAsync(
                    auditEvents, context, "dashboard.component.execute", "Failed",
                    "Dashboard", id.ToString(), new { componentId }, cancellationToken);
                return Results.Problem(
                    "The dashboard component could not be executed.",
                    statusCode: StatusCodes.Status400BadRequest);
            }
        });

        app.MapGet("/api/dashboards/users", async (
            IApplicationUserRepository users,
            CancellationToken cancellationToken) =>
            Results.Ok(await users.GetUsersAsync(cancellationToken)))
            .RequireAuthorization("ConnectionUseAccess")
            .WithTags("Dashboards");

        return app;
    }

    private static Guid GetUserId(HttpContext context)
    {
        var value = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId) ? userId : Guid.Empty;
    }

    private static bool IsAdmin(HttpContext context) =>
        context.User.IsInRole(nameof(Data.Dashboard.Domain.UserRole.Admin));
}
