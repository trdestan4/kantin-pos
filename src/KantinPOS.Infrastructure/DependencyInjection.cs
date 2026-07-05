using KantinPOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace KantinPOS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddKantinInfrastructure(this IServiceCollection services, IConfiguration? configuration = null)
    {
        if (configuration is not null)
        {
            var connectionString = configuration.GetConnectionString("KantinPosDatabase");
            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                services.AddDbContext<KantinPosDbContext>(options => options.UseNpgsql(connectionString));
            }
        }
        return services;
    }
}
