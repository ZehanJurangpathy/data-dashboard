using Data.Dashboard.Commands;
using Data.Dashboard.Queries;
using MediatR;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();
builder.Services.AddMediatR(options =>
    options.RegisterServicesFromAssemblies(
        typeof(CommandsAssemblyMarker).Assembly,
        typeof(QueriesAssemblyMarker).Assembly));

var app = builder.Build();

app.MapOpenApi();
app.MapScalarApiReference();
app.MapGet("/health", () => Results.Ok(new { status = "Healthy" }));

app.Run();

public partial class Program
{
}
