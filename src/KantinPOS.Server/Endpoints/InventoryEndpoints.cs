using KantinPOS.Contracts.Common;
using KantinPOS.Contracts.Inventory;
using KantinPOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KantinPOS.Server.Endpoints;

public static class InventoryEndpoints
{
    public static IEndpointRouteBuilder MapInventoryEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/inventory");
        group.MapGet("/", ListAsync);
        group.MapGet("/{productId:guid}", GetAsync);
        return app;
    }

    private static async Task<PagedResult<InventoryItemDto>> ListAsync(
        string? search,
        int? page,
        int? pageSize,
        KantinPosDbContext db,
        CancellationToken ct)
    {
        var effectivePage = page.GetValueOrDefault(1);
        var effectivePageSize = pageSize.GetValueOrDefault(25);
        effectivePage = effectivePage < 1 ? 1 : effectivePage;
        effectivePageSize = effectivePageSize is < 1 or > 100 ? 25 : effectivePageSize;
        var query = db.Products.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalizedSearch = search.Trim().ToUpperInvariant();
            query = query.Where(product =>
                product.NormalizedName.Contains(normalizedSearch)
                || (product.NormalizedSku != null && product.NormalizedSku.Contains(normalizedSearch)));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(product => product.Name)
            .Skip((effectivePage - 1) * effectivePageSize)
            .Take(effectivePageSize)
            .Select(product => new InventoryItemDto(
                product.Id,
                product.Name,
                product.Sku,
                product.Barcodes.Where(barcode => barcode.IsPrimary).Select(barcode => barcode.Barcode).FirstOrDefault(),
                db.InventoryLevels.Where(inventory => inventory.ProductId == product.Id).Select(inventory => inventory.Quantity).FirstOrDefault(),
                db.InventoryLevels.Where(inventory => inventory.ProductId == product.Id).Select(inventory => (DateTimeOffset?)inventory.UpdatedAtUtc).FirstOrDefault()))
            .ToListAsync(ct);

        return new PagedResult<InventoryItemDto>(items, effectivePage, effectivePageSize, total);
    }

    private static async Task<IResult> GetAsync(Guid productId, KantinPosDbContext db, CancellationToken ct)
    {
        var item = await db.Products.AsNoTracking()
            .Where(product => product.Id == productId)
            .Select(product => new InventoryItemDto(
                product.Id,
                product.Name,
                product.Sku,
                product.Barcodes.Where(barcode => barcode.IsPrimary).Select(barcode => barcode.Barcode).FirstOrDefault(),
                db.InventoryLevels.Where(inventory => inventory.ProductId == product.Id).Select(inventory => inventory.Quantity).FirstOrDefault(),
                db.InventoryLevels.Where(inventory => inventory.ProductId == product.Id).Select(inventory => (DateTimeOffset?)inventory.UpdatedAtUtc).FirstOrDefault()))
            .SingleOrDefaultAsync(ct);

        return item is null
            ? ApiResults.NotFound("ProductNotFound", "Product not found.")
            : Results.Ok(item);
    }
}
