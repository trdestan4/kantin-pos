using KantinPOS.Contracts.Catalog;
using KantinPOS.Domain.Catalog;
using KantinPOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KantinPOS.Server.Endpoints;

internal static class ProductQueries
{
    public static IQueryable<ProductDto> ProductDtoQuery(KantinPosDbContext db)
        => db.Products.AsNoTracking().Select(product => new ProductDto(
            product.Id,
            product.CategoryId,
            db.Categories.Where(category => category.Id == product.CategoryId).Select(category => category.Name).FirstOrDefault(),
            product.Sku,
            product.Name,
            product.Description,
            product.PurchasePrice,
            product.SalePrice,
            product.Currency,
            product.TaxRate,
            product.IsActive,
            product.AllowNegativeStock,
            db.InventoryLevels.Where(inventory => inventory.ProductId == product.Id).Select(inventory => inventory.Quantity).FirstOrDefault(),
            product.Barcodes.Where(barcode => barcode.IsPrimary).Select(barcode => barcode.Barcode).FirstOrDefault(),
            product.Barcodes
                .OrderByDescending(barcode => barcode.IsPrimary)
                .ThenBy(barcode => barcode.CreatedAtUtc)
                .Select(barcode => new ProductBarcodeDto(barcode.Id, barcode.Barcode, barcode.IsPrimary, barcode.CreatedAtUtc))
                .ToList(),
            product.CreatedAtUtc,
            product.UpdatedAtUtc));

    public static ProductSummaryDto ToSummary(Product product, decimal stock, string? categoryName)
        => new(
            product.Id,
            product.CategoryId,
            categoryName,
            product.Sku,
            product.Name,
            product.PurchasePrice,
            product.SalePrice,
            product.Currency,
            product.IsActive,
            product.Barcodes.Where(barcode => barcode.IsPrimary).Select(barcode => barcode.Barcode).FirstOrDefault(),
            stock);
}
