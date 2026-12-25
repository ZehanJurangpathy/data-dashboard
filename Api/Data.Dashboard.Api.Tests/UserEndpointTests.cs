using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Data.Dashboard.Api.Tests;

public class UserEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public UserEndpointTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CreateViewer_DoesNotAllowSqlEditorAuthorization()
    {
        var response = await _client.PostAsJsonAsync("/api/users", new
        {
            displayName = "Viewer User",
            email = $"viewer-{Guid.NewGuid()}@example.com",
            role = "Viewer",
            sqlEditorAuthorized = true,
            isActive = true
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateAnalyst_AllowsSqlEditorAuthorization()
    {
        var response = await _client.PostAsJsonAsync("/api/users", new
        {
            displayName = "Authorized Analyst",
            email = $"analyst-{Guid.NewGuid()}@example.com",
            role = "Analyst",
            sqlEditorAuthorized = true,
            isActive = true
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task GetUsers_ReturnsOk()
    {
        using var response = await _client.GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
