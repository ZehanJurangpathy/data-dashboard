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

public class VisualQueryEndpointTests
{
    [Fact]
    public async Task ViewerCannotUseQueryBuilder()
    {
        using var factory = new DashboardApiFactory();
        using var client = await CreateRoleClientAsync(factory, UserRole.Viewer);

        using var queries = await client.GetAsync("/api/query-builder/queries");
        using var preview = await client.PostAsJsonAsync(
            "/api/query-builder/preview",
            new
            {
                connectionId = Guid.NewGuid(),
                baseTable = new { schema = "dbo", name = "Orders" },
                joins = Array.Empty<object>(),
                columns = Array.Empty<object>(),
                filters = Array.Empty<object>(),
                sorts = Array.Empty<object>(),
                limit = 100
            });

        Assert.Equal(HttpStatusCode.Forbidden, queries.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, preview.StatusCode);
    }

    [Fact]
    public async Task AnalystCanSaveAndUpdateReusableQuery()
    {
        using var factory = new DashboardApiFactory();
        using var analyst = await CreateRoleClientAsync(factory, UserRole.Analyst);
        var definition = new
        {
            connectionId = Guid.NewGuid(),
            baseTable = new { schema = "dbo", name = "Orders" },
            joins = Array.Empty<object>(),
            columns = new[]
            {
                new
                {
                    table = new { schema = "dbo", name = "Orders" },
                    name = "Id",
                    alias = "OrderId",
                    aggregate = (string?)null
                }
            },
            filters = Array.Empty<object>(),
            sorts = Array.Empty<object>(),
            limit = 100
        };

        using var createResponse = await analyst.PostAsJsonAsync(
            "/api/query-builder/queries",
            new { name = "Orders preview", definition });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        using var createdDocument = JsonDocument.Parse(
            await createResponse.Content.ReadAsStringAsync());
        var id = createdDocument.RootElement.GetProperty("id").GetGuid();
        Assert.Equal(
            30,
            createdDocument.RootElement.GetProperty("definition").GetProperty("limit").GetInt32());
        var responseText = createdDocument.RootElement.GetRawText();
        Assert.DoesNotContain("EncryptedConnectionString", responseText, StringComparison.Ordinal);

        using var duplicateCreateResponse = await analyst.PostAsJsonAsync(
            "/api/query-builder/queries",
            new { name = "ORDERS PREVIEW", definition });
        Assert.Equal(HttpStatusCode.BadRequest, duplicateCreateResponse.StatusCode);

        using var updateResponse = await analyst.PutAsJsonAsync(
            $"/api/query-builder/queries/{id}",
            new
            {
                name = "Orders preview updated",
                definition
            });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        using var sameNameUpdateResponse = await analyst.PutAsJsonAsync(
            $"/api/query-builder/queries/{id}",
            new
            {
                name = "Orders preview updated",
                definition
            });
        Assert.Equal(HttpStatusCode.OK, sameNameUpdateResponse.StatusCode);

        using var secondCreateResponse = await analyst.PostAsJsonAsync(
            "/api/query-builder/queries",
            new { name = "Another query", definition });
        Assert.Equal(HttpStatusCode.Created, secondCreateResponse.StatusCode);
        using var secondCreatedDocument = JsonDocument.Parse(
            await secondCreateResponse.Content.ReadAsStringAsync());
        var secondId = secondCreatedDocument.RootElement.GetProperty("id").GetGuid();

        using var duplicateUpdateResponse = await analyst.PutAsJsonAsync(
            $"/api/query-builder/queries/{secondId}",
            new
            {
                name = "Orders preview updated",
                definition
            });
        Assert.Equal(HttpStatusCode.BadRequest, duplicateUpdateResponse.StatusCode);

        using var listResponse = await analyst.GetAsync(
            $"/api/query-builder/queries");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        using var list = JsonDocument.Parse(
            await listResponse.Content.ReadAsStringAsync());
        Assert.Contains(
            list.RootElement.EnumerateArray(),
            item => item.GetProperty("id").GetGuid() == id);

        using var deleteResponse = await analyst.DeleteAsync(
            $"/api/query-builder/queries/{id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<DataDashboardDbContext>();
        Assert.False(await dbContext.SavedQueries.AnyAsync(query => query.Id == id));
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
        using var login = JsonDocument.Parse(
            await loginResponse.Content.ReadAsStringAsync());
        var accessToken = login.RootElement.GetProperty("accessToken").GetString()!;

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);
        using var changeResponse = await client.PostAsJsonAsync(
            "/api/auth/change-password",
            new { newPassword = $"Changed{role}9!" });
        if (!changeResponse.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"Password change failed: {await changeResponse.Content.ReadAsStringAsync()}");
        }
        using var changed = JsonDocument.Parse(
            await changeResponse.Content.ReadAsStringAsync());
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            changed.RootElement.GetProperty("accessToken").GetString());
        return client;
    }
}
