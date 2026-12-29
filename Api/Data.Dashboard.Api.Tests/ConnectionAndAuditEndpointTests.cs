using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Data.Dashboard.Api.Endpoints.Auth;
using Data.Dashboard.Application;
using Data.Dashboard.Domain;
using Data.Dashboard.Repositories;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Data.Dashboard.Api.Tests;

public class ConnectionAndAuditEndpointTests
{
    [Fact]
    public void ConnectionSecretProtectorRejectsTamperedCiphertext()
    {
        var protector = new AesGcmConnectionSecretProtector(RandomNumberGenerator.GetBytes(32));
        var protectedValue = protector.Protect("private credential");
        var bytes = Convert.FromBase64String(protectedValue[3..]);
        bytes[^1] ^= 0x01;

        Assert.ThrowsAny<CryptographicException>(
            () => protector.Unprotect($"v1.{Convert.ToBase64String(bytes)}"));
    }

    [Fact]
    public async Task AdminCanCreateAndArchiveConnectionWithoutExposingSecret()
    {
        using var factory = new DashboardApiFactory();
        using var client = await factory.CreateAdminClientAsync();
        const string password = "secret-that-must-not-leak";
        using var createResponse = await client.PostAsJsonAsync("/api/connections", new
        {
            name = "Reporting",
            server = "sql.example.test",
            database = "Analytics",
            authenticationType = "SqlPassword",
            userName = "dashboard_reader",
            password,
            isActive = true
        });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var responseBody = await createResponse.Content.ReadAsStringAsync();
        Assert.DoesNotContain(password, responseBody, StringComparison.Ordinal);
        Assert.DoesNotContain("EncryptedConnectionString", responseBody, StringComparison.Ordinal);

        using var created = JsonDocument.Parse(responseBody);
        var id = created.RootElement.GetProperty("id").GetGuid();
        using (var scope = factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<DataDashboardDbContext>();
            var persisted = await dbContext.SqlServerConnections.SingleAsync(item => item.Id == id);
            Assert.DoesNotContain(password, persisted.EncryptedConnectionString, StringComparison.Ordinal);
            Assert.StartsWith("v1.", persisted.EncryptedConnectionString, StringComparison.Ordinal);

            var protector = scope.ServiceProvider.GetRequiredService<IConnectionSecretProtector>();
            var connectionString = new SqlConnectionStringBuilder(
                protector.Unprotect(persisted.EncryptedConnectionString));
            Assert.Equal(password, connectionString.Password);
            Assert.Equal("dashboard_reader", connectionString.UserID);
            Assert.Equal(ApplicationIntent.ReadOnly, connectionString.ApplicationIntent);
            Assert.True(connectionString.Encrypt);
            Assert.False(connectionString.TrustServerCertificate);
        }

        using var updateResponse = await client.PutAsJsonAsync($"/api/connections/{id}", new
        {
            name = "Reporting",
            server = "sql.example.test",
            database = "Analytics",
            authenticationType = "SqlPassword",
            userName = "dashboard_reader",
            password = "",
            isActive = true
        });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<DataDashboardDbContext>();
            var persisted = await dbContext.SqlServerConnections.SingleAsync(item => item.Id == id);
            var protector = scope.ServiceProvider.GetRequiredService<IConnectionSecretProtector>();
            var connectionString = new SqlConnectionStringBuilder(
                protector.Unprotect(persisted.EncryptedConnectionString));
            Assert.Equal(password, connectionString.Password);
        }

        using var archiveResponse = await client.PatchAsJsonAsync(
            $"/api/connections/{id}/status",
            new { isActive = false });
        Assert.Equal(HttpStatusCode.NoContent, archiveResponse.StatusCode);

        using var connectionsResponse = await client.GetAsync("/api/connections");
        using var connections = JsonDocument.Parse(await connectionsResponse.Content.ReadAsStringAsync());
        Assert.False(connections.RootElement[0].GetProperty("isActive").GetBoolean());
        Assert.False(connections.RootElement[0].TryGetProperty("password", out _));
        Assert.False(connections.RootElement[0].TryGetProperty("encryptedConnectionString", out _));

        using var auditResponse = await client.GetAsync("/api/audit?action=connections.create");
        Assert.Equal(HttpStatusCode.OK, auditResponse.StatusCode);
        using var audit = JsonDocument.Parse(await auditResponse.Content.ReadAsStringAsync());
        Assert.Contains(
            audit.RootElement.GetProperty("items").EnumerateArray(),
            item => item.GetProperty("action").GetString() == "connections.create");
        Assert.DoesNotContain(password, audit.RootElement.GetRawText(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AdminCanTestConnectionWithoutPersistingSecret()
    {
        using var factory = new DashboardApiFactory();
        using var client = await factory.CreateAdminClientAsync();
        const string password = "test-only-secret";
        using var response = await client.PostAsJsonAsync("/api/connections/test", new
        {
            name = "Transient",
            server = "sql.example.test",
            database = "Analytics",
            authenticationType = "SqlPassword",
            userName = "readonly",
            password
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(password, body, StringComparison.Ordinal);
        Assert.Equal(password, factory.ConnectionTester.LastTestedSettings?.Password);
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<DataDashboardDbContext>();
        Assert.Empty(await dbContext.SqlServerConnections.ToListAsync());
        var audit = await dbContext.AuditEvents
            .Where(item => item.Action == "connections.test")
            .ToListAsync();
        Assert.Single(audit);
        Assert.DoesNotContain(password, audit[0].MetadataJson ?? string.Empty, StringComparison.Ordinal);
    }

    [Fact]
    public void ConnectionTestTrustsServerCertificateByDefaultInDevelopment()
    {
        using var factory = new DashboardApiFactory();

        var options = factory.Services.GetRequiredService<SqlServerConnectionTlsOptions>();

        Assert.True(options.TrustServerCertificate);
    }

    [Fact]
    public void ConnectionTestCanRequireTrustedCertificateInDevelopment()
    {
        using var factory = new DashboardApiFactory(trustServerCertificate: false);

        var options = factory.Services.GetRequiredService<SqlServerConnectionTlsOptions>();

        Assert.False(options.TrustServerCertificate);
    }

    [Fact]
    public void ConnectionTestAlwaysRequiresTrustedCertificateOutsideDevelopment()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Connections:EncryptionKey"] = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=",
                ["Connections:TrustServerCertificate"] = "true"
            })
            .Build();
        var services = new ServiceCollection();
        services.AddDashboardRepositories(configuration, isDevelopment: false);
        using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<SqlServerConnectionTlsOptions>();

        Assert.False(options.TrustServerCertificate);
    }

    [Fact]
    public async Task WindowsIntegratedConnectionCanBeSaved()
    {
        using var factory = new DashboardApiFactory();
        using var client = await factory.CreateAdminClientAsync();
        using var response = await client.PostAsJsonAsync("/api/connections", new
        {
            name = "Integrated",
            server = "sql.example.test",
            database = "Analytics",
            authenticationType = "WindowsIntegrated",
            userName = (string?)null,
            password = (string?)null,
            isActive = true
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var id = body.RootElement.GetProperty("id").GetGuid();
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<DataDashboardDbContext>();
        var persisted = await dbContext.SqlServerConnections.SingleAsync(item => item.Id == id);
        var protector = scope.ServiceProvider.GetRequiredService<IConnectionSecretProtector>();
        var connectionString = new SqlConnectionStringBuilder(
            protector.Unprotect(persisted.EncryptedConnectionString));
        Assert.True(connectionString.IntegratedSecurity);
        Assert.True(persisted.IsActive);
    }

    [Fact]
    public async Task ConnectionAndAuditEndpointsRequireAdministrator()
    {
        using var factory = new DashboardApiFactory();
        using var client = await CreateRoleClientAsync(factory, UserRole.Viewer);

        using var connections = await client.GetAsync("/api/connections");
        using var audit = await client.GetAsync("/api/audit");
        using var availableConnections = await client.GetAsync("/api/connections/available");

        Assert.Equal(HttpStatusCode.Forbidden, connections.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, audit.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, availableConnections.StatusCode);
    }

    [Fact]
    public async Task AnalystCanReadOnlyActiveConnectionOptions()
    {
        using var factory = new DashboardApiFactory();
        using var admin = await factory.CreateAdminClientAsync();
        using var createResponse = await admin.PostAsJsonAsync("/api/connections", new
        {
            name = "Available",
            server = "sql.example.test",
            database = "Analytics",
            authenticationType = "WindowsIntegrated",
            userName = (string?)null,
            password = (string?)null,
            isActive = true
        });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        using var analyst = await CreateRoleClientAsync(factory, UserRole.Analyst);
        using var response = await analyst.GetAsync("/api/connections/available");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var options = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var option = Assert.Single(options.RootElement.EnumerateArray());
        Assert.Equal("Available", option.GetProperty("name").GetString());
        Assert.False(option.TryGetProperty("server", out _));
        Assert.False(option.TryGetProperty("password", out _));
    }

    [Fact]
    public async Task FailedLoginIsAuditedWithoutRecordingSubmittedEmail()
    {
        using var factory = new DashboardApiFactory();
        using var anonymousClient = factory.CreateClient();
        using var failedLogin = await anonymousClient.PostAsJsonAsync("/api/auth/login", new
        {
            email = "unknown-person@example.test",
            password = "not-a-valid-password"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, failedLogin.StatusCode);

        using var adminClient = await factory.CreateAdminClientAsync();
        using var auditResponse = await adminClient.GetAsync("/api/audit?action=auth.login&outcome=Failed");
        Assert.Equal(HttpStatusCode.OK, auditResponse.StatusCode);
        var responseText = await auditResponse.Content.ReadAsStringAsync();
        Assert.DoesNotContain("unknown-person@example.test", responseText, StringComparison.Ordinal);
        using var audit = JsonDocument.Parse(responseText);
        Assert.Contains(
            audit.RootElement.GetProperty("items").EnumerateArray(),
            item => item.GetProperty("action").GetString() == "auth.login"
                && item.GetProperty("outcome").GetString() == "Failed");
    }

    [Fact]
    public async Task InvalidAuditPagingReturnsValidationProblem()
    {
        using var factory = new DashboardApiFactory();
        using var client = await factory.CreateAdminClientAsync();

        using var response = await client.GetAsync("/api/audit?page=0");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static async Task<HttpClient> CreateRoleClientAsync(
        DashboardApiFactory factory,
        UserRole role)
    {
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            DisplayName = $"{role} Test User",
            Email = $"{role.ToString().ToLowerInvariant()}-{Guid.NewGuid():N}@example.test",
            Role = role,
            IsActive = true,
            MustChangePassword = false,
            PasswordHash = "unused-in-test"
        };

        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<IApplicationUserRepository>();
            await users.CreateAsync(user, CancellationToken.None);
        }

        var client = factory.CreateClient();
        var tokenService = factory.Services.GetRequiredService<JwtTokenService>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            tokenService.CreateAccessToken(user, DateTimeOffset.UtcNow));
        return client;
    }
}
