using KantinPOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace KantinPOS.Infrastructure;

public static class DependencyInjection
{
    public const string DatabaseConnectionName = "KantinPosDatabase";

    public static IServiceCollection AddKantinInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(DatabaseConnectionName);

        services.AddSingleton(new DatabaseConfigurationState(!string.IsNullOrWhiteSpace(connectionString)));

        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddDbContext<KantinPosDbContext>(options => options.UseNpgsql(connectionString));
        }

        return services;
    }
}

public sealed record DatabaseConfigurationState(bool IsConfigured);
