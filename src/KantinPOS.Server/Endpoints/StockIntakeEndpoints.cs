using System.Text.Json;
using KantinPOS.Contracts.Inventory;
using KantinPOS.Domain.Auditing;
using KantinPOS.Domain.Catalog;
using KantinPOS.Domain.Inventory;
using KantinPOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KantinPOS.Server.Endpoints;

public static class StockIntakeEndpoints
{
    public static IEndpointRouteBuilder MapStockIntakeEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/stock-intakes");
        group.MapPost("/", CreateAsync);
        group.MapGet("/{id:guid}", GetAsync);
        group.MapPost("/{id:guid}/scan", ScanAsync);
        group.MapPost("/{id:guid}/lines", AddLineAsync);
        group.MapPut("/{id:guid}/lines/{lineId:guid}", UpdateLineAsync);
        group.MapDelete("/{id:guid}/lines/{lineId:guid}", RemoveLineAsync);
        group.MapDelete("/{id:guid}/lines", ClearLinesAsync);
        group.MapPost("/{id:guid}/cancel", CancelAsync);
        group.MapPost("/{id:guid}/confirm", ConfirmAsync);
        return app;
    }

    private static async Task<IResult> CreateAsync(CreateStockIntakeRequest request, KantinPosDbContext db, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var intake = new StockIntake(request.ReferenceNumber, request.Notes, now);
        db.StockIntakes.Add(intake);
        db.AuditLogs.Add(new AuditLog("StockIntakeCreated", "StockIntake", intake.Id, null, "{}", now));
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/stock-intakes/{intake.Id}", await ToIntakeAsync(db, intake.Id, ct));
    }

    private static async Task<IResult> GetAsync(Guid id, KantinPosDbContext db, CancellationToken ct)
    {
        var intake = await ToIntakeAsync(db, id, ct);
        return intake is null
            ? ApiResults.NotFound("StockIntakeNotFound", "Stock intake not found.")
            : Results.Ok(intake);
    }

    private static async Task<IResult> ScanAsync(Guid id, ScanBarcodeRequest request, KantinPosDbContext db, CancellationToken ct)
    {
        string normalized;
        try
        {
            normalized = ProductBarcode.Normalize(request.Barcode);
        }
        catch (ArgumentException ex)
        {
            return ApiResults.Validation("InvalidBarcode", ex.Message);
        }

        var barcode = await db.ProductBarcodes.SingleOrDefaultAsync(x => x.Barcode == normalized, ct);
        if (barcode is null)
        {
            return ApiResults.NotFound("UnknownBarcode", "Barcode is not registered.");
        }

        return await AddOrIncrementLineAsync(id, barcode.ProductId, 1m, db, ct);
    }

    private static Task<IResult> AddLineAsync(Guid id, UpsertStockIntakeLineRequest request, KantinPosDbContext db, CancellationToken ct)
        => AddOrIncrementLineAsync(id, request.ProductId, request.Quantity, db, ct);

    private static async Task<IResult> UpdateLineAsync(Guid id, Guid lineId, UpdateStockIntakeLineRequest request, KantinPosDbContext db, CancellationToken ct)
    {
        var intake = await db.StockIntakes.Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (intake is null)
        {
            return ApiResults.NotFound("StockIntakeNotFound", "Stock intake not found.");
        }

        if (intake.Status != StockIntakeStatus.Draft)
        {
            return ApiResults.Conflict("StockIntakeNotDraft", "Stock intake is not Draft.");
        }

        if (intake.Lines.All(line => line.Id != lineId))
        {
            return ApiResults.NotFound("StockIntakeLineNotFound", "Stock intake line not found.");
        }

        try
        {
            intake.SetLine(lineId, request.Quantity);
        }
        catch (ArgumentOutOfRangeException ex)
        {
            return ApiResults.FromValidationException(ex);
        }

        db.AuditLogs.Add(new AuditLog("StockIntakeLineUpdated", "StockIntakeLine", lineId, id, "{}", DateTimeOffset.UtcNow));
        await db.SaveChangesAsync(ct);
        return Results.Ok(await ToIntakeAsync(db, id, ct));
    }

    private static async Task<IResult> RemoveLineAsync(Guid id, Guid lineId, KantinPosDbContext db, CancellationToken ct)
    {
        var intake = await db.StockIntakes.Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (intake is null)
        {
            return ApiResults.NotFound("StockIntakeNotFound", "Stock intake not found.");
        }

        if (intake.Status != StockIntakeStatus.Draft)
        {
            return ApiResults.Conflict("StockIntakeNotDraft", "Stock intake is not Draft.");
        }

        if (intake.Lines.All(line => line.Id != lineId))
        {
            return ApiResults.NotFound("StockIntakeLineNotFound", "Stock intake line not found.");
        }

        intake.RemoveLine(lineId);

        db.AuditLogs.Add(new AuditLog("StockIntakeLineRemoved", "StockIntakeLine", lineId, id, "{}", DateTimeOffset.UtcNow));
        await db.SaveChangesAsync(ct);
        return Results.Ok(await ToIntakeAsync(db, id, ct));
    }

    private static async Task<IResult> ClearLinesAsync(Guid id, KantinPosDbContext db, CancellationToken ct)
    {
        var intake = await db.StockIntakes.Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (intake is null)
        {
            return ApiResults.NotFound("StockIntakeNotFound", "Stock intake not found.");
        }

        try
        {
            intake.Clear();
        }
        catch (InvalidOperationException ex)
        {
            return ApiResults.FromValidationException(ex);
        }

        db.AuditLogs.Add(new AuditLog("StockIntakeCleared", "StockIntake", id, null, "{}", DateTimeOffset.UtcNow));
        await db.SaveChangesAsync(ct);
        return Results.Ok(await ToIntakeAsync(db, id, ct));
    }

    private static async Task<IResult> CancelAsync(Guid id, KantinPosDbContext db, CancellationToken ct)
    {
        var intake = await db.StockIntakes.Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (intake is null)
        {
            return ApiResults.NotFound("StockIntakeNotFound", "Stock intake not found.");
        }

        try
        {
            intake.Cancel(DateTimeOffset.UtcNow);
        }
        catch (InvalidOperationException ex)
        {
            return ApiResults.FromValidationException(ex);
        }

        db.AuditLogs.Add(new AuditLog("StockIntakeCancelled", "StockIntake", id, null, "{}", DateTimeOffset.UtcNow));
        await db.SaveChangesAsync(ct);
        return Results.Ok(await ToIntakeAsync(db, id, ct));
    }

    private static async Task<IResult> AddOrIncrementLineAsync(Guid id, Guid productId, decimal quantity, KantinPosDbContext db, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT \"Id\" FROM \"StockIntakes\" WHERE \"Id\" = {id} FOR UPDATE",
            ct);

        if (!await db.Products.AnyAsync(product => product.Id == productId && product.IsActive, ct))
        {
            return ApiResults.NotFound("ProductNotFound", "Active product not found.");
        }

        var intake = await db.StockIntakes.Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (intake is null)
        {
            return ApiResults.NotFound("StockIntakeNotFound", "Stock intake not found.");
        }

        try
        {
            var existing = intake.Lines.SingleOrDefault(x => x.ProductId == productId);
            var before = existing?.Quantity ?? 0m;
            var line = intake.AddOrIncrement(productId, quantity);
            var action = before == 0m ? "StockIntakeLineAdded" : "StockIntakeLineIncremented";
            var details = JsonSerializer.Serialize(new { productId, quantityBefore = before, quantityAfter = line.Quantity });
            db.AuditLogs.Add(new AuditLog(action, "StockIntakeLine", line.Id, id, details, DateTimeOffset.UtcNow));
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return Results.Ok(await ToIntakeAsync(db, id, ct));
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentOutOfRangeException)
        {
            await tx.RollbackAsync(ct);
            return ApiResults.FromValidationException(ex);
        }
        catch (DbUpdateException ex) when (ApiResults.IsUniqueViolation(ex))
        {
            await tx.RollbackAsync(ct);
            return ApiResults.Conflict("StockIntakeLineConflict", "Stock intake line was changed concurrently; retry after reloading the draft.");
        }
    }

    private static async Task<IResult> ConfirmAsync(Guid id, KantinPosDbContext db, ILogger<Program> logger, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        try
        {
            var affected = await db.StockIntakes
                .Where(x => x.Id == id && x.Status == StockIntakeStatus.Draft)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.Status, StockIntakeStatus.Confirmed)
                    .SetProperty(x => x.ConfirmedAtUtc, DateTimeOffset.UtcNow), ct);

            if (affected == 0)
            {
                var exists = await db.StockIntakes.AnyAsync(x => x.Id == id, ct);
                return exists
                    ? ApiResults.Conflict("StockIntakeAlreadyFinal", "Stock intake is already confirmed or cancelled.")
                    : ApiResults.NotFound("StockIntakeNotFound", "Stock intake not found.");
            }

            var intake = await db.StockIntakes.Include(x => x.Lines).SingleAsync(x => x.Id == id, ct);
            var now = intake.ConfirmedAtUtc ?? DateTimeOffset.UtcNow;

            if (intake.Lines.Count == 0)
            {
                throw new InvalidOperationException("Cannot confirm an empty stock intake.");
            }

            foreach (var line in intake.Lines)
            {
                if (!await db.Products.AnyAsync(product => product.Id == line.ProductId && product.IsActive, ct))
                {
                    throw new InvalidOperationException($"Active product not found: {line.ProductId}");
                }

                var level = await db.InventoryLevels.SingleOrDefaultAsync(x => x.ProductId == line.ProductId, ct);
                if (level is null)
                {
                    level = new InventoryLevel(line.ProductId, now);
                    db.InventoryLevels.Add(level);
                    await db.SaveChangesAsync(ct);
                }

                var before = level.Quantity;
                level.Increase(line.Quantity, now);
                db.StockMovements.Add(new StockMovement(
                    line.ProductId,
                    StockMovementType.StockIntake,
                    line.Quantity,
                    before,
                    before + line.Quantity,
                    "StockIntake",
                    intake.Id,
                    null,
                    now));
            }

            db.AuditLogs.Add(new AuditLog(
                "StockIntakeConfirmed",
                "StockIntake",
                intake.Id,
                null,
                JsonSerializer.Serialize(new { lineCount = intake.Lines.Count }),
                now));

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return Results.Ok(await ToIntakeAsync(db, id, ct));
        }
        catch (DbUpdateConcurrencyException ex)
        {
            logger.LogWarning(ex, "Concurrency conflict while confirming stock intake {StockIntakeId}", id);
            await tx.RollbackAsync(ct);
            return ApiResults.Conflict("ConcurrencyConflict", "Stock changed concurrently; reload and try again.");
        }
        catch (Exception ex) when (ex is InvalidOperationException or DbUpdateException)
        {
            logger.LogWarning(ex, "Stock intake confirmation failed for {StockIntakeId}", id);
            await tx.RollbackAsync(ct);
            return ApiResults.Conflict("StockIntakeConfirmationFailed", ex.Message);
        }
    }

    private static async Task<StockIntakeDto?> ToIntakeAsync(KantinPosDbContext db, Guid id, CancellationToken ct)
        => await db.StockIntakes.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new StockIntakeDto(
                x.Id,
                x.Status.ToString(),
                x.CreatedAtUtc,
                x.ConfirmedAtUtc,
                x.CancelledAtUtc,
                x.ReferenceNumber,
                x.Notes,
                x.Lines.OrderBy(line => line.Id)
                    .Select(line => new StockIntakeLineDto(
                        line.Id,
                        line.ProductId,
                        db.Products.Where(product => product.Id == line.ProductId).Select(product => product.Name).FirstOrDefault()!,
                        db.ProductBarcodes.Where(barcode => barcode.ProductId == line.ProductId && barcode.IsPrimary).Select(barcode => barcode.Barcode).FirstOrDefault(),
                        line.Quantity))
                    .ToList()))
            .SingleOrDefaultAsync(ct);
}
