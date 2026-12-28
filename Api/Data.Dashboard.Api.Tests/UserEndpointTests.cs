using System.Net;
using System.Net.Http.Json;

namespace Data.Dashboard.Api.Tests;

public class UserEndpointTests
{
    [Fact]
    public async Task CreateViewer_DoesNotAllowSqlEditorAuthorization()
    {
        using var factory = new DashboardApiFactory();
        using var client = await factory.CreateAdminClientAsync();
        var response = await client.PostAsJsonAsync("/api/users", new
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
        using var factory = new DashboardApiFactory();
        using var client = await factory.CreateAdminClientAsync();
        var response = await client.PostAsJsonAsync("/api/users", new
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
        using var factory = new DashboardApiFactory();
        using var client = await factory.CreateAdminClientAsync();
        using var response = await client.GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
