using Data.Dashboard.Application;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Data.Dashboard.Repositories;

public static class RepositoryRegistration
{
    public static IServiceCollection AddDashboardRepositories(
        this IServiceCollection services,
        IConfiguration configuration,
        bool isDevelopment)
    {
        var connectionString = configuration.GetConnectionString("ApplicationDatabase");
        var trustServerCertificate = false;
        if (isDevelopment)
        {
            var configuredTrust = configuration["Connections:TrustServerCertificate"];
            if (configuredTrust is null)
            {
                trustServerCertificate = true;
            }
            else if (!bool.TryParse(configuredTrust, out trustServerCertificate))
            {
                throw new InvalidOperationException(
                    "Connections:TrustServerCertificate must be true or false.");
            }
        }

        services.AddDbContext<DataDashboardDbContext>(options =>
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                options.UseInMemoryDatabase("DataDashboard");
            }
            else
            {
                options.UseSqlServer(connectionString);
            }
        });

        services.AddScoped<IApplicationUserRepository, ApplicationUserRepository>();
        var encryptionKey = configuration["Connections:EncryptionKey"];
        if (string.IsNullOrWhiteSpace(encryptionKey))
        {
            throw new InvalidOperationException("Connections:EncryptionKey must be configured.");
        }

        byte[] key;
        try
        {
            key = Convert.FromBase64String(encryptionKey);
        }
        catch (FormatException exception)
        {
            throw new InvalidOperationException(
                "Connections:EncryptionKey must be a base64-encoded 32-byte key.",
                exception);
        }

        if (key.Length != 32)
        {
            CryptographicOperations.ZeroMemory(key);
            throw new InvalidOperationException(
                "Connections:EncryptionKey must be a base64-encoded 32-byte key.");
        }

        services.AddSingleton<IConnectionSecretProtector>(
            new AesGcmConnectionSecretProtector(key));
        services.AddSingleton(new SqlServerConnectionTlsOptions(trustServerCertificate));
        CryptographicOperations.ZeroMemory(key);
        services.AddScoped<ISqlServerConnectionRepository, SqlServerConnectionRepository>();
        services.AddScoped<ISqlServerConnectionTester, SqlServerConnectionTester>();
        services.AddScoped<IAuditEventRepository, AuditEventRepository>();
        services.AddScoped<ISavedQueryRepository, SavedQueryRepository>();
        services.AddScoped<IVisualQueryRepository, VisualQueryRepository>();
        services.AddScoped<IDashboardRepository, DashboardRepository>();
        return services;
    }
}
