using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;

namespace Data.Dashboard.Api.Tests;

public class AuthenticationEndpointTests
{
    [Fact]
    public async Task BootstrapAdminUsesConfiguredPasswordAndMustChangePassword()
    {
        using var factory = new DashboardApiFactory();
        using var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<Data.Dashboard.Application.IApplicationUserRepository>();
        var admin = await users.FindByEmailAsync("admin@example.test", CancellationToken.None);

        Assert.NotNull(admin);
        Assert.Equal(Data.Dashboard.Domain.UserRole.Admin, admin.Role);
        Assert.True(admin.MustChangePassword);
        Assert.Equal(
            Microsoft.AspNetCore.Identity.PasswordVerificationResult.Success,
            scope.ServiceProvider
                .GetRequiredService<Microsoft.AspNetCore.Identity.IPasswordHasher<Data.Dashboard.Domain.ApplicationUser>>()
                .VerifyHashedPassword(admin, admin.PasswordHash, "TempAdmin9!"));
    }

    [Fact]
    public async Task UserMustChangeTemporaryPasswordBeforeAccessingProtectedEndpoints()
    {
        using var factory = new DashboardApiFactory();
        using var adminClient = await factory.CreateAdminClientAsync();
        using var anonymousClient = factory.CreateClient();
        using var anonymousResponse = await anonymousClient.GetAsync("/api/users");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);

        using var createResponse = await adminClient.PostAsJsonAsync("/api/users", new
        {
            displayName = "First Login User",
            email = $"first-login-{Guid.NewGuid():N}@example.test",
            role = "Admin",
            sqlEditorAuthorized = false,
            isActive = true
        });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        using var created = JsonDocument.Parse(await createResponse.Content.ReadAsStringAsync());
        var email = created.RootElement.GetProperty("user").GetProperty("email").GetString()!;
        var temporaryPassword = created.RootElement.GetProperty("temporaryPassword").GetString()!;
        Assert.InRange(temporaryPassword.Length, 8, 16);
        Assert.False(created.RootElement.GetProperty("user").TryGetProperty("passwordHash", out _));

        using var userClient = factory.CreateClient();
        using var temporaryLoginResponse = await userClient.PostAsJsonAsync("/api/auth/login", new
        {
            email,
            password = temporaryPassword
        });
        Assert.Equal(HttpStatusCode.OK, temporaryLoginResponse.StatusCode);
        using var temporaryLogin = JsonDocument.Parse(await temporaryLoginResponse.Content.ReadAsStringAsync());
        Assert.True(temporaryLogin.RootElement.GetProperty("user").GetProperty("mustChangePassword").GetBoolean());
        userClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            temporaryLogin.RootElement.GetProperty("accessToken").GetString());

        using var deniedResponse = await userClient.GetAsync("/api/users");
        Assert.Equal(HttpStatusCode.Forbidden, deniedResponse.StatusCode);

        using var changeResponse = await userClient.PostAsJsonAsync("/api/auth/change-password", new
        {
            newPassword = "ChangedPass9!"
        });
        Assert.Equal(HttpStatusCode.OK, changeResponse.StatusCode);
        using var changedSession = JsonDocument.Parse(await changeResponse.Content.ReadAsStringAsync());
        Assert.False(changedSession.RootElement.GetProperty("user").GetProperty("mustChangePassword").GetBoolean());
        userClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            changedSession.RootElement.GetProperty("accessToken").GetString());

        using var allowedResponse = await userClient.GetAsync("/api/users");
        Assert.Equal(HttpStatusCode.OK, allowedResponse.StatusCode);
    }

    [Fact]
    public async Task PasswordResetIsOneTimeAndDoesNotEnumerateAccounts()
    {
        using var factory = new DashboardApiFactory();
        using var adminClient = await factory.CreateAdminClientAsync();
        var email = $"reset-{Guid.NewGuid():N}@example.test";
        using var createResponse = await adminClient.PostAsJsonAsync("/api/users", new
        {
            displayName = "Reset User",
            email,
            role = "Viewer",
            sqlEditorAuthorized = false,
            isActive = true
        });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        using var unknownResponse = await adminClient.PostAsJsonAsync("/api/auth/forgot-password", new
        {
            email = $"missing-{Guid.NewGuid():N}@example.test"
        });
        using var knownResponse = await adminClient.PostAsJsonAsync("/api/auth/forgot-password", new { email });
        Assert.Equal(HttpStatusCode.Accepted, unknownResponse.StatusCode);
        Assert.Equal(unknownResponse.StatusCode, knownResponse.StatusCode);

        var resetLink = factory.EmailSender.LastResetLink;
        Assert.NotNull(resetLink);
        var link = new Uri(resetLink);
        var query = QueryHelpers.ParseQuery(link.Query);
        var token = query["token"].ToString();

        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<Data.Dashboard.Application.IApplicationUserRepository>();
            var resetUser = await users.FindByEmailAsync(email, CancellationToken.None);
            Assert.NotNull(resetUser?.PasswordResetTokenHash);
            Assert.Equal(64, resetUser.PasswordResetTokenHash.Length);
            Assert.NotEqual(token, resetUser.PasswordResetTokenHash);
        }

        using var resetResponse = await adminClient.PostAsJsonAsync("/api/auth/reset-password", new
        {
            email,
            token,
            newPassword = "ResetPass9!",
            confirmPassword = "ResetPass9!"
        });
        Assert.Equal(HttpStatusCode.NoContent, resetResponse.StatusCode);

        using var reusedResponse = await adminClient.PostAsJsonAsync("/api/auth/reset-password", new
        {
            email,
            token,
            newPassword = "AnotherPass9!",
            confirmPassword = "AnotherPass9!"
        });
        Assert.Equal(HttpStatusCode.BadRequest, reusedResponse.StatusCode);
        Assert.Contains("no longer valid", await reusedResponse.Content.ReadAsStringAsync());

        using var userClient = factory.CreateClient();
        using var loginResponse = await userClient.PostAsJsonAsync("/api/auth/login", new
        {
            email,
            password = "ResetPass9!"
        });
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
    }

    [Fact]
    public async Task ResetRejectsPasswordsOutsideConfiguredLength()
    {
        using var factory = new DashboardApiFactory();
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/auth/reset-password", new
        {
            email = "user@example.test",
            token = "invalid",
            newPassword = "short",
            confirmPassword = "short"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task FiveFailedLoginsLockAccount()
    {
        using var factory = new DashboardApiFactory();
        using var adminClient = await factory.CreateAdminClientAsync();
        var email = $"locked-{Guid.NewGuid():N}@example.test";
        using var createResponse = await adminClient.PostAsJsonAsync("/api/users", new
        {
            displayName = "Locked User",
            email,
            role = "Viewer",
            sqlEditorAuthorized = false,
            isActive = true
        });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        using var created = JsonDocument.Parse(await createResponse.Content.ReadAsStringAsync());
        var password = created.RootElement.GetProperty("temporaryPassword").GetString()!;

        using var userClient = factory.CreateClient();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var failedLogin = await userClient.PostAsJsonAsync("/api/auth/login", new
            {
                email,
                password = "WrongPass9!"
            });
            Assert.Equal(HttpStatusCode.Unauthorized, failedLogin.StatusCode);
        }

        using var lockedLogin = await userClient.PostAsJsonAsync("/api/auth/login", new { email, password });
        Assert.Equal(HttpStatusCode.Unauthorized, lockedLogin.StatusCode);
    }
}
