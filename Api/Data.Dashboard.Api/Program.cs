using Data.Dashboard.Commands;
using Data.Dashboard.Queries;
using Data.Dashboard.Repositories;
using Data.Dashboard.Api.Endpoints.User;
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
app.MapUserEndpoints();

app.Run();

public partial class Program
{
}
