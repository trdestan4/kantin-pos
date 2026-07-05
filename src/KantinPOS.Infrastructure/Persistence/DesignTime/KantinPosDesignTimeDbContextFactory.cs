using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace KantinPOS.Infrastructure.Persistence.DesignTime;

public sealed class KantinPosDesignTimeDbContextFactory : IDesignTimeDbContextFactory<KantinPosDbContext>
{
    public KantinPosDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("KANTINPOS_EF_CONNECTION")
            ?? "Host=localhost;Port=5432;Database=kantinpos_design;Username=kantinpos;Password=LOCAL_SECRET";

        var options = new DbContextOptionsBuilder<KantinPosDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new KantinPosDbContext(options);
    }
}
