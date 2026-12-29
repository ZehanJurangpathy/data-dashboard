using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Data.Dashboard.Application;
using Data.Dashboard.Api.Endpoints.Auth;
using Data.Dashboard.Domain;
using Data.Dashboard.Repositories;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Data.Dashboard.Api.Tests;

public sealed class DashboardApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"DashboardTests-{Guid.NewGuid():N}";
    private readonly bool? _trustServerCertificate;

    public DashboardApiFactory()
        : this(null)
    {
    }

    internal DashboardApiFactory(bool? trustServerCertificate)
    {
        _trustServerCertificate = trustServerCertificate;
    }

    public TestPasswordResetEmailSender EmailSender { get; } = new();
    public TestSqlServerConnectionTester ConnectionTester { get; } = new();

    public async Task<HttpClient> CreateAdminClientAsync()
    {
        var client = CreateClient();
        using (var scope = Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<IApplicationUserRepository>();
            var admin = await users.FindByEmailAsync("admin@example.test", CancellationToken.None);
            if (admin is null)
            {
                admin = new ApplicationUser
                {
                    DisplayName = "Test Administrator",
                    Email = "admin@example.test",
                    Role = UserRole.Admin,
                    IsActive = true,
                    MustChangePassword = true
                };
                admin.PasswordHash = scope.ServiceProvider
                    .GetRequiredService<IPasswordHasher<ApplicationUser>>()
                    .HashPassword(admin, "TempAdmin9!");
                await users.CreateAsync(admin, CancellationToken.None);
            }
            else
            {
                admin.Role = UserRole.Admin;
                admin.IsActive = true;
                admin.MustChangePassword = true;
                admin.PasswordHash = scope.ServiceProvider
                    .GetRequiredService<IPasswordHasher<ApplicationUser>>()
                    .HashPassword(admin, "TempAdmin9!");
                await users.SaveAuthenticationChangesAsync(CancellationToken.None);
            }
        }

        using var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "admin@example.test",
            password = "TempAdmin9!"
        });
        loginResponse.EnsureSuccessStatusCode();
        using var login = JsonDocument.Parse(await loginResponse.Content.ReadAsStringAsync());
        var accessToken = login.RootElement.GetProperty("accessToken").GetString()!;
        if (login.RootElement.GetProperty("user").GetProperty("mustChangePassword").GetBoolean())
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            using var changeResponse = await client.PostAsJsonAsync("/api/auth/change-password", new
            {
                newPassword = "ChangedAdmin9!"
            });
            if (!changeResponse.IsSuccessStatusCode)
            {
                var responseBody = await changeResponse.Content.ReadAsStringAsync();
                var challenge = string.Join(", ", changeResponse.Headers.WwwAuthenticate);
                throw new InvalidOperationException(
                    $"Test admin password change failed ({changeResponse.StatusCode}). {challenge} {responseBody}");
            }

            using var changed = JsonDocument.Parse(await changeResponse.Content.ReadAsStringAsync());
            accessToken = changed.RootElement.GetProperty("accessToken").GetString()!;
        }

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting(
            "Connections:EncryptionKey",
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=");
        if (_trustServerCertificate.HasValue)
        {
            builder.UseSetting(
                "Connections:TrustServerCertificate",
                _trustServerCertificate.Value.ToString());
        }

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:ApplicationDatabase"] = string.Empty,
                ["Connections:EncryptionKey"] = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=",
                ["BootstrapAdmin:Email"] = "admin@example.test",
                ["BootstrapAdmin:DisplayName"] = "Test Administrator",
                ["BootstrapAdmin:Password"] = "TempAdmin9!"
            });
        });
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<DataDashboardDbContext>>();
            services.RemoveAll<DbContextOptions<DataDashboardDbContext>>();
            services.RemoveAll<DataDashboardDbContext>();
            services.AddDbContext<DataDashboardDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName));
            services.RemoveAll<IPasswordResetEmailSender>();
            services.AddSingleton(EmailSender);
            services.AddSingleton<IPasswordResetEmailSender>(
                provider => provider.GetRequiredService<TestPasswordResetEmailSender>());
            services.RemoveAll<ISqlServerConnectionTester>();
            services.AddSingleton(ConnectionTester);
            services.AddSingleton<ISqlServerConnectionTester>(
                provider => provider.GetRequiredService<TestSqlServerConnectionTester>());
        });
    }
}

public sealed class TestSqlServerConnectionTester : ISqlServerConnectionTester
{
    public SqlServerConnectionSettings? LastTestedSettings { get; private set; }

    public Task TestAsync(
        SqlServerConnectionSettings settings,
        CancellationToken cancellationToken)
    {
        LastTestedSettings = settings;
        return Task.CompletedTask;
    }
}

public sealed class TestPasswordResetEmailSender : IPasswordResetEmailSender
{
    public string? LastResetLink { get; private set; }

    public Task SendPasswordResetAsync(
        string email,
        string resetLink,
        CancellationToken cancellationToken)
    {
        LastResetLink = resetLink;
        return Task.CompletedTask;
    }
}
