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
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("ApplicationDatabase");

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
        CryptographicOperations.ZeroMemory(key);
        services.AddScoped<ISqlServerConnectionRepository, SqlServerConnectionRepository>();
        services.AddScoped<ISqlServerConnectionTester, SqlServerConnectionTester>();
        services.AddScoped<IAuditEventRepository, AuditEventRepository>();
        return services;
    }
}
