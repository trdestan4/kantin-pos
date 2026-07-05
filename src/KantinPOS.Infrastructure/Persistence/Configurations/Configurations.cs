using KantinPOS.Domain.Auditing;
using KantinPOS.Domain.Catalog;
using KantinPOS.Domain.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KantinPOS.Infrastructure.Persistence.Configurations;

public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(Category.NameMaxLength).IsRequired();
        builder.Property(x => x.NormalizedName).HasMaxLength(Category.NameMaxLength).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000);
        builder.HasIndex(x => x.NormalizedName).IsUnique().HasFilter("\"IsActive\" = true");
    }
}

public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Sku).HasMaxLength(Product.SkuMaxLength);
        builder.Property(x => x.NormalizedSku).HasMaxLength(Product.SkuMaxLength);
        builder.Property(x => x.Name).HasMaxLength(Product.NameMaxLength).IsRequired();
        builder.Property(x => x.NormalizedName).HasMaxLength(Product.NameMaxLength).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(2000);
        builder.Property(x => x.PurchasePrice).HasPrecision(18, 2);
        builder.Property(x => x.SalePrice).HasPrecision(18, 2);
        builder.Property(x => x.TaxRate).HasPrecision(5, 2);
        builder.Property(x => x.Currency).HasMaxLength(3).IsRequired();
        builder.HasIndex(x => x.NormalizedSku).IsUnique().HasFilter("\"NormalizedSku\" IS NOT NULL");
        builder.HasIndex(x => x.NormalizedName);

        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Barcodes)
            .WithOne()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class ProductBarcodeConfiguration : IEntityTypeConfiguration<ProductBarcode>
{
    public void Configure(EntityTypeBuilder<ProductBarcode> builder)
    {
        builder.ToTable("ProductBarcodes");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Barcode).HasMaxLength(ProductBarcode.BarcodeMaxLength).IsRequired();
        builder.HasIndex(x => x.Barcode).IsUnique();
        builder.HasIndex(x => x.ProductId).IsUnique().HasFilter("\"IsPrimary\" = true");

        builder.HasOne<Product>()
            .WithMany(x => x.Barcodes)
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class InventoryLevelConfiguration : IEntityTypeConfiguration<InventoryLevel>
{
    public void Configure(EntityTypeBuilder<InventoryLevel> builder)
    {
        builder.ToTable("InventoryLevels");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Quantity).HasPrecision(18, 3);
        builder.HasIndex(x => x.ProductId).IsUnique();

        builder.HasOne<Product>()
            .WithOne()
            .HasForeignKey<InventoryLevel>(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        builder.ToTable("StockMovements");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.MovementType).HasConversion<string>().HasMaxLength(40);
        builder.Property(x => x.QuantityDelta).HasPrecision(18, 3);
        builder.Property(x => x.QuantityBefore).HasPrecision(18, 3);
        builder.Property(x => x.QuantityAfter).HasPrecision(18, 3);
        builder.Property(x => x.ReferenceType).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(500);
        builder.HasIndex(x => new { x.ReferenceType, x.ReferenceId });

        builder.HasOne<Product>()
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class StockIntakeConfiguration : IEntityTypeConfiguration<StockIntake>
{
    public void Configure(EntityTypeBuilder<StockIntake> builder)
    {
        builder.ToTable("StockIntakes");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.ReferenceNumber).HasMaxLength(80);
        builder.Property(x => x.Notes).HasMaxLength(2000);
        builder.HasMany(x => x.Lines)
            .WithOne()
            .HasForeignKey(x => x.StockIntakeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class StockIntakeLineConfiguration : IEntityTypeConfiguration<StockIntakeLine>
{
    public void Configure(EntityTypeBuilder<StockIntakeLine> builder)
    {
        builder.ToTable("StockIntakeLines");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Quantity).HasPrecision(18, 3);
        builder.HasIndex(x => new { x.StockIntakeId, x.ProductId }).IsUnique();

        builder.HasOne<StockIntake>()
            .WithMany(x => x.Lines)
            .HasForeignKey(x => x.StockIntakeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Product>()
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Action).HasMaxLength(80).IsRequired();
        builder.Property(x => x.EntityType).HasMaxLength(80).IsRequired();
        builder.Property(x => x.DetailsJson).HasColumnType("jsonb");
        builder.HasIndex(x => x.CreatedAtUtc);
    }
}
