using KantinPOS.Domain.Auditing;
using KantinPOS.Domain.Catalog;
using KantinPOS.Domain.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KantinPOS.Infrastructure.Persistence.Configurations;

public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{ public void Configure(EntityTypeBuilder<Category> b) { b.ToTable("Categories"); b.HasKey(x=>x.Id); b.Property(x=>x.Name).HasMaxLength(Category.NameMaxLength).IsRequired(); b.Property(x=>x.NormalizedName).HasMaxLength(Category.NameMaxLength).IsRequired(); b.Property(x=>x.Description).HasMaxLength(1000); b.HasIndex(x=>x.NormalizedName).IsUnique().HasFilter("\"IsActive\" = true"); } }
public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{ public void Configure(EntityTypeBuilder<Product> b) { b.ToTable("Products"); b.HasKey(x=>x.Id); b.Property(x=>x.Sku).HasMaxLength(Product.SkuMaxLength); b.Property(x=>x.NormalizedSku).HasMaxLength(Product.SkuMaxLength); b.Property(x=>x.Name).HasMaxLength(Product.NameMaxLength).IsRequired(); b.Property(x=>x.NormalizedName).HasMaxLength(Product.NameMaxLength).IsRequired(); b.Property(x=>x.Description).HasMaxLength(2000); b.Property(x=>x.PurchasePrice).HasPrecision(18,2); b.Property(x=>x.SalePrice).HasPrecision(18,2); b.Property(x=>x.TaxRate).HasPrecision(5,2); b.Property(x=>x.Currency).HasMaxLength(3).IsRequired(); b.HasIndex(x=>x.NormalizedSku).IsUnique().HasFilter("\"NormalizedSku\" IS NOT NULL"); b.HasIndex(x=>x.NormalizedName); b.HasMany(x=>x.Barcodes).WithOne().HasForeignKey(x=>x.ProductId).OnDelete(DeleteBehavior.Cascade); } }
public sealed class ProductBarcodeConfiguration : IEntityTypeConfiguration<ProductBarcode>
{ public void Configure(EntityTypeBuilder<ProductBarcode> b) { b.ToTable("ProductBarcodes"); b.HasKey(x=>x.Id); b.Property(x=>x.Barcode).HasMaxLength(ProductBarcode.BarcodeMaxLength).IsRequired(); b.HasIndex(x=>x.Barcode).IsUnique(); b.HasIndex(x=>new{x.ProductId,x.IsPrimary}); } }
public sealed class InventoryLevelConfiguration : IEntityTypeConfiguration<InventoryLevel>
{ public void Configure(EntityTypeBuilder<InventoryLevel> b) { b.ToTable("InventoryLevels"); b.HasKey(x=>x.Id); b.Property(x=>x.Quantity).HasPrecision(18,3); b.Property(x=>x.Version).IsRowVersion(); b.HasIndex(x=>x.ProductId).IsUnique(); } }
public sealed class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{ public void Configure(EntityTypeBuilder<StockMovement> b) { b.ToTable("StockMovements"); b.HasKey(x=>x.Id); b.Property(x=>x.MovementType).HasConversion<string>().HasMaxLength(40); b.Property(x=>x.QuantityDelta).HasPrecision(18,3); b.Property(x=>x.QuantityBefore).HasPrecision(18,3); b.Property(x=>x.QuantityAfter).HasPrecision(18,3); b.Property(x=>x.ReferenceType).HasMaxLength(80).IsRequired(); b.Property(x=>x.Reason).HasMaxLength(500); b.HasIndex(x=>new{x.ReferenceType,x.ReferenceId}); } }
public sealed class StockIntakeConfiguration : IEntityTypeConfiguration<StockIntake>
{ public void Configure(EntityTypeBuilder<StockIntake> b) { b.ToTable("StockIntakes"); b.HasKey(x=>x.Id); b.Property(x=>x.Status).HasConversion<string>().HasMaxLength(30); b.Property(x=>x.ReferenceNumber).HasMaxLength(80); b.Property(x=>x.Notes).HasMaxLength(2000); b.HasMany(x=>x.Lines).WithOne().HasForeignKey(x=>x.StockIntakeId).OnDelete(DeleteBehavior.Cascade); } }
public sealed class StockIntakeLineConfiguration : IEntityTypeConfiguration<StockIntakeLine>
{ public void Configure(EntityTypeBuilder<StockIntakeLine> b) { b.ToTable("StockIntakeLines"); b.HasKey(x=>x.Id); b.Property(x=>x.Quantity).HasPrecision(18,3); b.HasIndex(x=>new{x.StockIntakeId,x.ProductId}).IsUnique(); } }
public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{ public void Configure(EntityTypeBuilder<AuditLog> b) { b.ToTable("AuditLogs"); b.HasKey(x=>x.Id); b.Property(x=>x.Action).HasMaxLength(80).IsRequired(); b.Property(x=>x.EntityType).HasMaxLength(80).IsRequired(); b.Property(x=>x.DetailsJson).HasColumnType("jsonb"); b.HasIndex(x=>x.CreatedAtUtc); } }
