using Data.Dashboard.Commands;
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

        users.MapGet("/", async (ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new GetUsersQuery(), cancellationToken)));

        users.MapGet("/{id:guid}", async (
            Guid id,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var user = await sender.Send(new GetUserQuery(id), cancellationToken);
            return user is null ? Results.NotFound() : Results.Ok(user);
        });

        users.MapPost("/", async (
            CreateUserRequest request,
            ISender sender,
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

                return Results.Created(
                    $"/api/users/{user.Id}",
                    new CreatedUserResponse(user, temporaryPassword));
            }
            catch (ArgumentException exception)
            {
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

                return user is null ? Results.NotFound() : Results.Ok(user);
            }
            catch (ArgumentException exception)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    [exception.ParamName ?? "request"] = [exception.Message]
                });
            }
        });

        users.MapDelete("/{id:guid}", async (
            Guid id,
            ISender sender,
            CancellationToken cancellationToken) =>
            await sender.Send(new DeleteUserCommand(id), cancellationToken)
                ? Results.NoContent()
                : Results.NotFound());

        return app;
    }
}
