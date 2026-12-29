using Data.Dashboard.Commands;
using Data.Dashboard.Api;
using Data.Dashboard.Application;
using Data.Dashboard.Queries;
using Data.Dashboard.Api.Endpoints.Auth;
using MediatR;

namespace Data.Dashboard.Api.Endpoints.User;

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var users = app.MapGroup("/api/users")
            .WithTags("Users")
            .RequireAuthorization("AdminAccess");

        users.MapGet("/", async (
            ISender sender,
            IAuditEventRepository auditEvents,
            HttpContext context,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetUsersQuery(), cancellationToken);
            await AuditEventRecorder.RecordAsync(
                auditEvents, context, "users.list", "Succeeded", "User", null, null, cancellationToken);
            return Results.Ok(result);
        });

        users.MapGet("/{id:guid}", async (
            Guid id,
            ISender sender,
            IAuditEventRepository auditEvents,
            HttpContext context,
            CancellationToken cancellationToken) =>
        {
            var user = await sender.Send(new GetUserQuery(id), cancellationToken);
            await AuditEventRecorder.RecordAsync(
                auditEvents,
                context,
                "users.read",
                user is null ? "Failed" : "Succeeded",
                "User",
                id.ToString(),
                null,
                cancellationToken);
            return user is null ? Results.NotFound() : Results.Ok(user);
        });

        users.MapPost("/", async (
            CreateUserRequest request,
            ISender sender,
            IAuditEventRepository auditEvents,
            HttpContext context,
            CancellationToken cancellationToken) =>
        {
            var temporaryPassword = PasswordRules.GenerateTemporaryPassword();
            try
            {
                var user = await sender.Send(
                    new CreateUserCommand(
                        request.DisplayName,
                        request.Email,
                        request.Role,
                        request.SqlEditorAuthorized,
                        temporaryPassword,
                        request.IsActive),
                    cancellationToken);
                await AuditEventRecorder.RecordAsync(
                    auditEvents,
                    context,
                    "users.create",
                    "Succeeded",
                    "User",
                    user.Id.ToString(),
                    new { user.Role, user.IsActive, user.SqlEditorAuthorized },
                    cancellationToken);

                return Results.Created(
                    $"/api/users/{user.Id}",
                    new CreatedUserResponse(user, temporaryPassword));
            }
            catch (ArgumentException exception)
            {
                await AuditEventRecorder.RecordAsync(
                    auditEvents, context, "users.create", "Failed", "User", null, null, cancellationToken);
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    [exception.ParamName ?? "request"] = [exception.Message]
                });
            }
        });

        users.MapPut("/{id:guid}", async (
            Guid id,
            UpdateUserRequest request,
            ISender sender,
            IAuditEventRepository auditEvents,
            HttpContext context,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var user = await sender.Send(
                    new UpdateUserCommand(
                        id,
                        request.DisplayName,
                        request.Email,
                        request.Role,
                        request.SqlEditorAuthorized,
                        request.IsActive),
                    cancellationToken);
                await AuditEventRecorder.RecordAsync(
                    auditEvents,
                    context,
                    "users.update",
                    user is null ? "Failed" : "Succeeded",
                    "User",
                    id.ToString(),
                    user is null ? null : new { user.Role, user.IsActive, user.SqlEditorAuthorized },
                    cancellationToken);

                return user is null ? Results.NotFound() : Results.Ok(user);
            }
            catch (ArgumentException exception)
            {
                await AuditEventRecorder.RecordAsync(
                    auditEvents, context, "users.update", "Failed", "User", id.ToString(), null, cancellationToken);
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    [exception.ParamName ?? "request"] = [exception.Message]
                });
            }
        });

        users.MapDelete("/{id:guid}", async (
            Guid id,
            ISender sender,
            IAuditEventRepository auditEvents,
            HttpContext context,
            CancellationToken cancellationToken) =>
        {
            var deleted = await sender.Send(new DeleteUserCommand(id), cancellationToken);
            await AuditEventRecorder.RecordAsync(
                auditEvents,
                context,
                "users.delete",
                deleted ? "Succeeded" : "Failed",
                "User",
                id.ToString(),
                null,
                cancellationToken);
            return deleted ? Results.NoContent() : Results.NotFound();
        });

        return app;
    }
}
