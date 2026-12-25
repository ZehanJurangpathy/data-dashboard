using Data.Dashboard.Application;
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
        return services;
    }
}
