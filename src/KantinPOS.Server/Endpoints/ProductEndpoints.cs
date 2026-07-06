using KantinPOS.Contracts.Catalog;
using KantinPOS.Contracts.Common;
using KantinPOS.Domain.Auditing;
using KantinPOS.Domain.Catalog;
using KantinPOS.Domain.Inventory;
using KantinPOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KantinPOS.Server.Endpoints;

public static class ProductEndpoints
{
    public static IEndpointRouteBuilder MapProductEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/products");
        group.MapGet("/", ListAsync);
        group.MapGet("/{id:guid}", GetAsync);
        group.MapPost("/", CreateAsync);
        group.MapPut("/{id:guid}", UpdateAsync);
        group.MapPost("/{productId:guid}/barcodes", AddBarcodeAsync);
        group.MapPut("/{productId:guid}/barcodes/{barcodeId:guid}/primary", MakeBarcodePrimaryAsync);
        group.MapDelete("/{productId:guid}/barcodes/{barcodeId:guid}", DeleteBarcodeAsync);
        group.MapGet("/by-barcode/{barcode}", GetByBarcodeAsync);
        return app;
    }

    private static async Task<PagedResult<ProductSummaryDto>> ListAsync(
        string? search,
        bool? active,
        Guid? categoryId,
        int? page,
        int? pageSize,
        KantinPosDbContext db,
        CancellationToken ct)
    {
        var effectivePage = page.GetValueOrDefault(1);
        var effectivePageSize = pageSize.GetValueOrDefault(25);
        effectivePage = effectivePage < 1 ? 1 : effectivePage;
        effectivePageSize = effectivePageSize is < 1 or > 100 ? 25 : effectivePageSize;
        var query = db.Products.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalizedSearch = search.Trim().ToUpperInvariant();
            query = query.Where(product =>
                product.NormalizedName.Contains(normalizedSearch)
                || (product.NormalizedSku != null && product.NormalizedSku.Contains(normalizedSearch))
                || product.Barcodes.Any(barcode => barcode.Barcode.Contains(search.Trim())));
        }

        if (active.HasValue)
        {
            query = query.Where(product => product.IsActive == active.Value);
        }

        if (categoryId.HasValue)
        {
            query = query.Where(product => product.CategoryId == categoryId.Value);
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(product => product.Name)
            .Skip((effectivePage - 1) * effectivePageSize)
            .Take(effectivePageSize)
            .Select(product => new ProductSummaryDto(
                product.Id,
                product.CategoryId,
                db.Categories.Where(category => category.Id == product.CategoryId).Select(category => category.Name).FirstOrDefault(),
                product.Sku,
                product.Name,
                product.PurchasePrice,
                product.SalePrice,
                product.Currency,
                product.IsActive,
                db.ProductBarcodes.Where(barcode => barcode.ProductId == product.Id && barcode.IsPrimary).Select(barcode => barcode.Barcode).FirstOrDefault(),
                db.InventoryLevels.Where(inventory => inventory.ProductId == product.Id).Select(inventory => inventory.Quantity).FirstOrDefault()))
            .ToListAsync(ct);

        return new PagedResult<ProductSummaryDto>(items, effectivePage, effectivePageSize, total);
    }

    private static async Task<IResult> GetAsync(Guid id, KantinPosDbContext db, CancellationToken ct)
    {
        var product = await ProductQueries.ProductDtoQuery(db).SingleOrDefaultAsync(x => x.Id == id, ct);
        return product is null
            ? ApiResults.NotFound("ProductNotFound", "Product not found.")
            : Results.Ok(product);
    }

    private static async Task<IResult> CreateAsync(CreateProductRequest request, KantinPosDbContext db, CancellationToken ct)
    {
        var categoryValidation = await ValidateCategoryAsync(request.CategoryId, db, ct);
        if (categoryValidation is not null)
        {
            return categoryValidation;
        }

        try
        {
            var now = DateTimeOffset.UtcNow;
            var product = new Product(
                request.CategoryId,
                request.Sku,
                request.Name,
                request.Description,
                request.PurchasePrice,
                request.SalePrice,
                request.Currency,
                request.TaxRate,
                request.AllowNegativeStock,
                now);

            db.Products.Add(product);
            db.InventoryLevels.Add(new InventoryLevel(product.Id, now));
            db.AuditLogs.Add(new AuditLog("ProductCreated", "Product", product.Id, null, "{}", now));
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/products/{product.Id}", await ProductQueries.ProductDtoQuery(db).SingleAsync(x => x.Id == product.Id, ct));
        }
        catch (DbUpdateException ex) when (ApiResults.IsUniqueViolation(ex))
        {
            return ApiResults.Conflict("DuplicateProduct", "A product with this SKU already exists.");
        }
        catch (Exception ex) when (ex is ArgumentException or ArgumentOutOfRangeException)
        {
            return ApiResults.FromValidationException(ex);
        }
    }

    private static async Task<IResult> UpdateAsync(Guid id, UpdateProductRequest request, KantinPosDbContext db, CancellationToken ct)
    {
        var categoryValidation = await ValidateCategoryAsync(request.CategoryId, db, ct);
        if (categoryValidation is not null)
        {
            return categoryValidation;
        }

        var product = await db.Products.Include(x => x.Barcodes).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (product is null)
        {
            return ApiResults.NotFound("ProductNotFound", "Product not found.");
        }

        try
        {
            var now = DateTimeOffset.UtcNow;
            product.Update(
                request.CategoryId,
                request.Sku,
                request.Name,
                request.Description,
                request.PurchasePrice,
                request.SalePrice,
                request.Currency,
                request.TaxRate,
                request.AllowNegativeStock,
                now);

            if (request.IsActive)
            {
                product.Activate(now);
            }
            else
            {
                product.Deactivate(now);
            }

            db.AuditLogs.Add(new AuditLog("ProductUpdated", "Product", product.Id, null, "{}", now));
            await db.SaveChangesAsync(ct);
            return Results.Ok(await ProductQueries.ProductDtoQuery(db).SingleAsync(x => x.Id == product.Id, ct));
        }
        catch (DbUpdateException ex) when (ApiResults.IsUniqueViolation(ex))
        {
            return ApiResults.Conflict("DuplicateProduct", "A product with this SKU already exists.");
        }
        catch (Exception ex) when (ex is ArgumentException or ArgumentOutOfRangeException)
        {
            return ApiResults.FromValidationException(ex);
        }
    }

    private static async Task<IResult> AddBarcodeAsync(Guid productId, AddBarcodeRequest request, KantinPosDbContext db, CancellationToken ct)
    {
        var product = await db.Products.Include(x => x.Barcodes).SingleOrDefaultAsync(x => x.Id == productId, ct);
        if (product is null)
        {
            return ApiResults.NotFound("ProductNotFound", "Product not found.");
        }

        if (!product.IsActive)
        {
            return ApiResults.Conflict("InactiveProduct", "Barcodes cannot be added to inactive products.");
        }

        try
        {
            var normalized = ProductBarcode.Normalize(request.Barcode);
            if (await db.ProductBarcodes.AnyAsync(x => x.Barcode == normalized, ct))
            {
                return ApiResults.Conflict("DuplicateBarcode", "Barcode already exists.");
            }

            var now = DateTimeOffset.UtcNow;
            var barcode = product.AddBarcode(normalized, request.IsPrimary, now);
            db.AuditLogs.Add(new AuditLog("BarcodeAdded", "ProductBarcode", barcode.Id, product.Id, "{}", now));
            await db.SaveChangesAsync(ct);
            return Results.Created(
                $"/api/products/{productId}/barcodes/{barcode.Id}",
                new ProductBarcodeDto(barcode.Id, barcode.Barcode, barcode.IsPrimary, barcode.CreatedAtUtc));
        }
        catch (DbUpdateException ex) when (ApiResults.IsUniqueViolation(ex))
        {
            return ApiResults.Conflict("DuplicateBarcode", "Barcode already exists or product already has a primary barcode.");
        }
        catch (Exception ex) when (ex is ArgumentException or ArgumentOutOfRangeException)
        {
            return ApiResults.FromValidationException(ex);
        }
    }

    private static async Task<IResult> MakeBarcodePrimaryAsync(Guid productId, Guid barcodeId, KantinPosDbContext db, CancellationToken ct)
    {
        var product = await db.Products.Include(x => x.Barcodes).SingleOrDefaultAsync(x => x.Id == productId, ct);
        if (product is null)
        {
            return ApiResults.NotFound("ProductNotFound", "Product not found.");
        }

        if (product.Barcodes.All(x => x.Id != barcodeId))
        {
            return ApiResults.NotFound("BarcodeNotFound", "Barcode not found.");
        }

        var now = DateTimeOffset.UtcNow;
        product.PromoteBarcode(barcodeId, now);
        db.AuditLogs.Add(new AuditLog("BarcodePrimaryChanged", "ProductBarcode", barcodeId, productId, "{}", now));
        await db.SaveChangesAsync(ct);
        return Results.Ok(await ProductQueries.ProductDtoQuery(db).SingleAsync(x => x.Id == productId, ct));
    }

    private static async Task<IResult> DeleteBarcodeAsync(Guid productId, Guid barcodeId, KantinPosDbContext db, CancellationToken ct)
    {
        var product = await db.Products.Include(x => x.Barcodes).SingleOrDefaultAsync(x => x.Id == productId, ct);
        if (product is null)
        {
            return ApiResults.NotFound("ProductNotFound", "Product not found.");
        }

        if (product.Barcodes.All(x => x.Id != barcodeId))
        {
            return ApiResults.NotFound("BarcodeNotFound", "Barcode not found.");
        }

        var now = DateTimeOffset.UtcNow;
        product.RemoveBarcode(barcodeId, now);
        db.AuditLogs.Add(new AuditLog("BarcodeRemoved", "ProductBarcode", barcodeId, productId, "{}", now));
        await db.SaveChangesAsync(ct);
        return Results.Ok(await ProductQueries.ProductDtoQuery(db).SingleAsync(x => x.Id == productId, ct));
    }

    private static async Task<IResult> GetByBarcodeAsync(string barcode, KantinPosDbContext db, CancellationToken ct)
    {
        string normalized;
        try
        {
            normalized = ProductBarcode.Normalize(barcode);
        }
        catch (ArgumentException ex)
        {
            return ApiResults.Validation("InvalidBarcode", ex.Message);
        }

        var productId = await db.ProductBarcodes
            .Where(x => x.Barcode == normalized)
            .Select(x => x.ProductId)
            .SingleOrDefaultAsync(ct);

        return productId == Guid.Empty
            ? ApiResults.NotFound("UnknownBarcode", "Barcode is not registered.")
            : Results.Ok(await ProductQueries.ProductDtoQuery(db).SingleAsync(x => x.Id == productId, ct));
    }

    private static async Task<IResult?> ValidateCategoryAsync(Guid? categoryId, KantinPosDbContext db, CancellationToken ct)
    {
        if (categoryId is null)
        {
            return null;
        }

        var category = await db.Categories.AsNoTracking().SingleOrDefaultAsync(x => x.Id == categoryId.Value, ct);
        if (category is null)
        {
            return ApiResults.NotFound("CategoryNotFound", "Category not found.");
        }

        return category.IsActive ? null : ApiResults.Conflict("CategoryInactive", "Inactive category cannot be assigned to a product.");
    }
}
