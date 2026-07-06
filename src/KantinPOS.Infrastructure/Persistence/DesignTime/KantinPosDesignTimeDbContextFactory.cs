using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace KantinPOS.Infrastructure.Persistence.DesignTime;

public sealed class KantinPosDesignTimeDbContextFactory : IDesignTimeDbContextFactory<KantinPosDbContext>
{
    public KantinPosDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("KANTINPOS_EF_CONNECTION")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__KantinPosDatabase")
            ?? throw new InvalidOperationException(
                "Set KANTINPOS_EF_CONNECTION or ConnectionStrings__KantinPosDatabase before running EF Core design-time commands.");

        var options = new DbContextOptionsBuilder<KantinPosDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new KantinPosDbContext(options);
    }
}
