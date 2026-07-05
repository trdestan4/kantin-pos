namespace KantinPOS.Contracts.Inventory;
public sealed record InventoryItemDto(Guid ProductId, string ProductName, string? Sku, string? PrimaryBarcode, decimal Quantity, DateTimeOffset? UpdatedAtUtc);
public sealed record CreateStockIntakeRequest(string? ReferenceNumber, string? Notes);
public sealed record ScanBarcodeRequest(string Barcode);
public sealed record UpsertStockIntakeLineRequest(Guid ProductId, decimal Quantity);
public sealed record UpdateStockIntakeLineRequest(decimal Quantity);
public sealed record StockIntakeLineDto(Guid Id, Guid ProductId, string ProductName, string? Barcode, decimal Quantity);
public sealed record StockIntakeDto(Guid Id, string Status, DateTimeOffset CreatedAtUtc, DateTimeOffset? ConfirmedAtUtc, DateTimeOffset? CancelledAtUtc, string? ReferenceNumber, string? Notes, IReadOnlyList<StockIntakeLineDto> Lines);
