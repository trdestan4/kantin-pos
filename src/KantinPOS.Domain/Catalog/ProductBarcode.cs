namespace KantinPOS.Domain.Catalog;
public sealed class ProductBarcode
{
    public const int BarcodeMaxLength = 128;
    private ProductBarcode() { Barcode = string.Empty; }
    public ProductBarcode(Guid productId, string barcode, bool isPrimary, DateTimeOffset now)
    { Id = Guid.NewGuid(); ProductId = productId; Barcode = Normalize(barcode); IsPrimary = isPrimary; CreatedAtUtc = now; }
    public Guid Id { get; private set; }
    public Guid ProductId { get; private set; }
    public string Barcode { get; private set; }
    public bool IsPrimary { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public void SetPrimary(bool value) => IsPrimary = value;
    public static string Normalize(string barcode)
    {
        if (string.IsNullOrWhiteSpace(barcode)) throw new ArgumentException("Barcode is required.", nameof(barcode));
        var trimmed = barcode.Trim();
        if (trimmed.Length > BarcodeMaxLength) throw new ArgumentException($"Barcode max length is {BarcodeMaxLength}.", nameof(barcode));
        return trimmed;
    }
}
