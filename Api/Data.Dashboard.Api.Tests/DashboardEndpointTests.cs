using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Data.Dashboard.Application;
using Data.Dashboard.Domain;
using Data.Dashboard.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Data.Dashboard.Api.Tests;

public class DashboardEndpointTests
{
    [Fact]
    public async Task ViewerCannotCreateOrEditDashboards()
    {
        using var factory = new DashboardApiFactory();
        using var viewer = await CreateRoleClientAsync(factory, UserRole.Viewer);

        using var create = await viewer.PostAsJsonAsync("/api/dashboards/", new
        {
            name = "Private dashboard",
            components = Array.Empty<object>(),
            shares = Array.Empty<object>()
        });
        using var update = await viewer.PutAsJsonAsync("/api/dashboards/00000000-0000-0000-0000-000000000001", new
        {
            name = "Updated",
            components = Array.Empty<object>(),
            shares = Array.Empty<object>()
        });

        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);
    }

    [Fact]
    public async Task NamedShareAllowsViewerToOpenOnlySharedDashboard()
    {
        using var factory = new DashboardApiFactory();
        using var analyst = await CreateRoleClientAsync(factory, UserRole.Analyst);
        using var viewer = await CreateRoleClientAsync(factory, UserRole.Viewer);
        var viewerId = await GetViewerIdAsync(factory);

        using var create = await analyst.PostAsJsonAsync("/api/dashboards/", new
        {
            name = "Shared revenue",
            components = Array.Empty<object>(),
            shares = new[]
            {
                new { userId = viewerId, canEdit = false }
            }
        });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        using var createdDocument = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        var dashboardId = createdDocument.RootElement.GetProperty("id").GetGuid();

        using var viewerDetail = await viewer.GetAsync($"/api/dashboards/{dashboardId}");
        Assert.Equal(HttpStatusCode.OK, viewerDetail.StatusCode);

        using var viewerList = await viewer.GetAsync("/api/dashboards/");
        Assert.Equal(HttpStatusCode.OK, viewerList.StatusCode);
        using var listDocument = JsonDocument.Parse(await viewerList.Content.ReadAsStringAsync());
        Assert.Contains(
            listDocument.RootElement.EnumerateArray(),
            item => item.GetProperty("id").GetGuid() == dashboardId);

        using var viewerUpdate = await viewer.PutAsJsonAsync($"/api/dashboards/{dashboardId}", new
        {
            name = "Viewer changed name",
            components = Array.Empty<object>(),
            shares = Array.Empty<object>()
        });
        Assert.Equal(HttpStatusCode.Forbidden, viewerUpdate.StatusCode);
    }

    [Fact]
    public async Task DuplicateDashboardNamesAreRejectedCaseInsensitively()
    {
        using var factory = new DashboardApiFactory();
        using var analyst = await CreateRoleClientAsync(factory, UserRole.Analyst);
        var request = new
        {
            name = "Executive summary",
            components = Array.Empty<object>(),
            shares = Array.Empty<object>()
        };

        using var first = await analyst.PostAsJsonAsync("/api/dashboards/", request);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        using var duplicate = await analyst.PostAsJsonAsync("/api/dashboards/", new
        {
            name = "EXECUTIVE SUMMARY",
            components = Array.Empty<object>(),
            shares = Array.Empty<object>()
        });

        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
    }

    [Fact]
    public async Task DeletingSavedQueryRemovesReferencingComponents()
    {
        using var factory = new DashboardApiFactory();
        using var analyst = await CreateRoleClientAsync(factory, UserRole.Analyst);
        Guid savedQueryId;

        using (var scope = factory.Services.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<ISavedQueryRepository>();
            var saved = await repository.CreateAsync(
                "Dashboard source",
                new VisualQueryDefinition(
                    Guid.NewGuid(),
                    new VisualQueryTableReference("dbo", "Orders"),
                    [],
                    [new VisualQueryColumn(
                        new VisualQueryTableReference("dbo", "Orders"),
                        "Id",
                        null,
                        null)],
                    [],
                    [],
                    30),
                Guid.NewGuid(),
                CancellationToken.None);
            savedQueryId = saved.Id;
        }

        using var create = await analyst.PostAsJsonAsync("/api/dashboards/", new
        {
            name = "Query-backed dashboard",
            components = new[]
            {
                new
                {
                    savedQueryId,
                    type = "Table",
                    title = "Orders",
                    x = 0,
                    y = 0,
                    width = 6,
                    height = 3,
                    configuration = new { }
                }
            },
            shares = Array.Empty<object>()
        });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<ISavedQueryRepository>();
            Assert.True(await repository.DeleteAsync(savedQueryId, CancellationToken.None));
            var dbContext = scope.ServiceProvider.GetRequiredService<DataDashboardDbContext>();
            Assert.False(await dbContext.DashboardComponents.AnyAsync(
                component => component.SavedQueryId == savedQueryId));
        }
    }

    [Fact]
    public async Task DashboardGridLayoutMustStayInsideGrid()
    {
        using var factory = new DashboardApiFactory();
        using var analyst = await CreateRoleClientAsync(factory, UserRole.Analyst);

        using var widthResponse = await analyst.PostAsJsonAsync("/api/dashboards/", new
        {
            name = "Invalid wide component",
            components = new[]
            {
                new
                {
                    savedQueryId = Guid.NewGuid(),
                    type = "Table",
                    title = "Orders",
                    x = 0,
                    y = 0,
                    width = 13,
                    height = 3,
                    configuration = new { }
                }
            },
            shares = Array.Empty<object>()
        });

        Assert.Equal(HttpStatusCode.BadRequest, widthResponse.StatusCode);

        using var overflowResponse = await analyst.PostAsJsonAsync("/api/dashboards/", new
        {
            name = "Invalid overflowing component",
            components = new[]
            {
                new
                {
                    savedQueryId = Guid.NewGuid(),
                    type = "Table",
                    title = "Orders",
                    x = 8,
                    y = 0,
                    width = 6,
                    height = 3,
                    configuration = new { }
                }
            },
            shares = Array.Empty<object>()
        });

        Assert.Equal(HttpStatusCode.BadRequest, overflowResponse.StatusCode);
    }

    [Fact]
    public async Task AnalystCanUpdateDashboardComponentsAndShares()
    {
        using var factory = new DashboardApiFactory();
        using var analyst = await CreateRoleClientAsync(factory, UserRole.Analyst);
        Guid savedQueryId;

        using (var scope = factory.Services.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<ISavedQueryRepository>();
            var saved = await repository.CreateAsync(
                "Update test source",
                new VisualQueryDefinition(
                    Guid.NewGuid(),
                    new VisualQueryTableReference("dbo", "Orders"),
                    [],
                    [new VisualQueryColumn(
                        new VisualQueryTableReference("dbo", "Orders"),
                        "OrderId",
                        null,
                        null)],
                    [],
                    [],
                    30),
                Guid.NewGuid(),
                CancellationToken.None);
            savedQueryId = saved.Id;
        }

        using var create = await analyst.PostAsJsonAsync("/api/dashboards/", new
        {
            name = "Editable dashboard",
            components = new[]
            {
                new
                {
                    savedQueryId,
                    type = "Table",
                    title = "Initial title",
                    x = 0,
                    y = 0,
                    width = 6,
                    height = 3,
                    configuration = new { xField = "OrderId", yField = "OrderId" }
                }
            },
            shares = Array.Empty<object>()
        });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        using var createdDocument = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        var dashboardId = createdDocument.RootElement.GetProperty("id").GetGuid();
        var componentId = createdDocument.RootElement
            .GetProperty("components")[0]
            .GetProperty("id")
            .GetGuid();

        using var update = await analyst.PutAsJsonAsync($"/api/dashboards/{dashboardId}", new
        {
            name = "Editable dashboard",
            components = new[]
            {
                new
                {
                    id = componentId,
                    savedQueryId,
                    type = "Bar",
                    title = "Updated title",
                    x = 6,
                    y = 2,
                    width = 6,
                    height = 4,
                    configuration = new { xField = "OrderId", yField = "OrderId" }
                }
            },
            shares = Array.Empty<object>()
        });

        Assert.True(
            update.StatusCode == HttpStatusCode.OK,
            await update.Content.ReadAsStringAsync());
        using var updatedDocument = JsonDocument.Parse(await update.Content.ReadAsStringAsync());
        var updatedComponent = updatedDocument.RootElement.GetProperty("components")[0];
        Assert.Equal("Updated title", updatedComponent.GetProperty("title").GetString());
        Assert.Equal("Bar", updatedComponent.GetProperty("type").GetString());
    }

    private static async Task<Guid> GetViewerIdAsync(DashboardApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<IApplicationUserRepository>();
        var viewer = (await users.GetUsersAsync(CancellationToken.None))
            .Single(user => user.Role == UserRole.Viewer);
        return viewer.Id;
    }

    private static async Task<HttpClient> CreateRoleClientAsync(
        DashboardApiFactory factory,
        UserRole role)
    {
        var email = $"{role.ToString().ToLowerInvariant()}-{Guid.NewGuid():N}@example.test";
        var password = $"Temp{role}9!";
        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<IApplicationUserRepository>();
            var user = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                DisplayName = $"{role} Test User",
                Email = email,
                Role = role,
                IsActive = true,
                MustChangePassword = true
            };
            user.PasswordHash = scope.ServiceProvider
                .GetRequiredService<IPasswordHasher<ApplicationUser>>()
                .HashPassword(user, password);
            await users.CreateAsync(user, CancellationToken.None);
        }

        var client = factory.CreateClient();
        using var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email,
            password
        });
        loginResponse.EnsureSuccessStatusCode();
        using var login = JsonDocument.Parse(await loginResponse.Content.ReadAsStringAsync());
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.RootElement.GetProperty("accessToken").GetString());
        using var changeResponse = await client.PostAsJsonAsync(
            "/api/auth/change-password",
            new { newPassword = $"Changed{role}9!" });
        if (!changeResponse.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"Password change failed: {await changeResponse.Content.ReadAsStringAsync()}");
        }
        using var changed = JsonDocument.Parse(await changeResponse.Content.ReadAsStringAsync());
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            changed.RootElement.GetProperty("accessToken").GetString());
        return client;
    }
}
