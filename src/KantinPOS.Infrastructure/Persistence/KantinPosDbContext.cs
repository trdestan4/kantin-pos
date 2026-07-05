using KantinPOS.Domain.Auditing;
using KantinPOS.Domain.Catalog;
using KantinPOS.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace KantinPOS.Infrastructure.Persistence;

public sealed class KantinPosDbContext(DbContextOptions<KantinPosDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductBarcode> ProductBarcodes => Set<ProductBarcode>();
    public DbSet<InventoryLevel> InventoryLevels => Set<InventoryLevel>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<StockIntake> StockIntakes => Set<StockIntake>();
    public DbSet<StockIntakeLine> StockIntakeLines => Set<StockIntakeLine>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.ApplyConfigurationsFromAssembly(typeof(KantinPosDbContext).Assembly);
}
