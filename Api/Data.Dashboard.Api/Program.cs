using Data.Dashboard.Commands;
using Data.Dashboard.Queries;
using Data.Dashboard.Application;
using Data.Dashboard.Domain;
using Data.Dashboard.Repositories;
using MediatR;
using Scalar.AspNetCore;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddMediatR(options =>
    options.RegisterServicesFromAssemblies(
        typeof(CommandsAssemblyMarker).Assembly,
        typeof(QueriesAssemblyMarker).Assembly));
builder.Services.AddDashboardRepositories(builder.Configuration);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<DataDashboardDbContext>();
    await dbContext.Database.EnsureCreatedAsync();
}

app.MapOpenApi();
app.MapScalarApiReference();
app.MapGet("/health", () => Results.Ok(new { status = "Healthy" }));

var users = app.MapGroup("/api/users").WithTags("Users");

users.MapGet("/", async (ISender sender, CancellationToken cancellationToken) =>
    Results.Ok(await sender.Send(new GetUsersQuery(), cancellationToken)));

users.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
{
    var user = await sender.Send(new GetUserQuery(id), cancellationToken);
    return user is null ? Results.NotFound() : Results.Ok(user);
});

users.MapPost("/", async (CreateUserRequest request, ISender sender, CancellationToken cancellationToken) =>
{
    try
    {
        var user = await sender.Send(
            new CreateUserCommand(
                request.DisplayName,
                request.Email,
                request.Role,
                request.SqlEditorAuthorized,
                request.IsActive),
            cancellationToken);

        return Results.Created($"/api/users/{user.Id}", user);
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

app.Run();

public partial class Program
{
}
