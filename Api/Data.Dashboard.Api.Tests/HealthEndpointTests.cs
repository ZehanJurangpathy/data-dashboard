using System.Net;

namespace Data.Dashboard.Api.Tests;

public class HealthEndpointTests : IClassFixture<DashboardApiFactory>
{
    private readonly HttpClient _client;

    public HealthEndpointTests(DashboardApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetHealth_ReturnsHealthyStatus()
    {
        using var response = await _client.GetAsync("/health");
        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Healthy", content);
    }
}
