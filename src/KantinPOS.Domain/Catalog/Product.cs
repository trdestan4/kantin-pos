namespace KantinPOS.Domain.Catalog;

public sealed class Product
{
    public const int NameMaxLength = 180;
    public const int SkuMaxLength = 64;

    private Product()
    {
        Name = string.Empty;
        NormalizedName = string.Empty;
        Currency = string.Empty;
        Barcodes = new List<ProductBarcode>();
    }

    public Product(
        Guid? categoryId,
        string? sku,
        string name,
        string? description,
        decimal purchasePrice,
        decimal salePrice,
        string currency,
        decimal taxRate,
        bool allowNegativeStock,
        DateTimeOffset now)
    {
        Id = Guid.NewGuid();
        Barcodes = new List<ProductBarcode>();
        IsActive = true;
        CreatedAtUtc = now;
        Update(categoryId, sku, name, description, purchasePrice, salePrice, currency, taxRate, allowNegativeStock, now);
    }

    public Guid Id { get; private set; }
    public Guid? CategoryId { get; private set; }
    public string? Sku { get; private set; }
    public string? NormalizedSku { get; private set; }
    public string Name { get; private set; }
    public string NormalizedName { get; private set; }
    public string? Description { get; private set; }
    public decimal PurchasePrice { get; private set; }
    public decimal SalePrice { get; private set; }
    public string Currency { get; private set; }
    public decimal TaxRate { get; private set; }
    public bool IsActive { get; private set; }
    public bool AllowNegativeStock { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public List<ProductBarcode> Barcodes { get; private set; }

    public void Update(
        Guid? categoryId,
        string? sku,
        string name,
        string? description,
        decimal purchasePrice,
        decimal salePrice,
        string currency,
        decimal taxRate,
        bool allowNegativeStock,
        DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Product name is required.", nameof(name));
        }

        var trimmedName = name.Trim();
        if (trimmedName.Length > NameMaxLength)
        {
            throw new ArgumentException($"Product name max length is {NameMaxLength}.", nameof(name));
        }

        if (purchasePrice < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(purchasePrice), "Purchase price cannot be negative.");
        }

        if (salePrice < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(salePrice), "Sale price cannot be negative.");
        }

        if (taxRate < 0m || taxRate > 100m)
        {
            throw new ArgumentOutOfRangeException(nameof(taxRate), "Tax rate must be between 0 and 100.");
        }

        var normalizedCurrency = NormalizeCurrency(currency);
        var trimmedSku = string.IsNullOrWhiteSpace(sku) ? null : sku.Trim();
        if (trimmedSku?.Length > SkuMaxLength)
        {
            throw new ArgumentException($"SKU max length is {SkuMaxLength}.", nameof(sku));
        }

        CategoryId = categoryId;
        Sku = trimmedSku;
        NormalizedSku = trimmedSku?.ToUpperInvariant();
        Name = trimmedName;
        NormalizedName = trimmedName.ToUpperInvariant();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        PurchasePrice = decimal.Round(purchasePrice, 2);
        SalePrice = decimal.Round(salePrice, 2);
        Currency = normalizedCurrency;
        TaxRate = decimal.Round(taxRate, 2);
        AllowNegativeStock = allowNegativeStock;
        UpdatedAtUtc = now;
    }

    public void Activate(DateTimeOffset now)
    {
        IsActive = true;
        UpdatedAtUtc = now;
    }

    public void Deactivate(DateTimeOffset now)
    {
        IsActive = false;
        UpdatedAtUtc = now;
    }

    public ProductBarcode AddBarcode(string barcode, bool isPrimary, DateTimeOffset now)
    {
        var shouldBePrimary = isPrimary || Barcodes.Count == 0;
        var entity = new ProductBarcode(Id, barcode, shouldBePrimary, now);

        if (shouldBePrimary)
        {
            foreach (var existing in Barcodes)
            {
                existing.SetPrimary(false);
            }
        }

        Barcodes.Add(entity);
        UpdatedAtUtc = now;
        return entity;
    }

    public void PromoteBarcode(Guid barcodeId, DateTimeOffset now)
    {
        var target = Barcodes.Single(x => x.Id == barcodeId);
        foreach (var existing in Barcodes)
        {
            existing.SetPrimary(existing.Id == target.Id);
        }

        UpdatedAtUtc = now;
    }

    public void RemoveBarcode(Guid barcodeId, DateTimeOffset now)
    {
        var existing = Barcodes.Single(x => x.Id == barcodeId);
        var wasPrimary = existing.IsPrimary;
        Barcodes.Remove(existing);

        if (wasPrimary && Barcodes.Count > 0)
        {
            Barcodes.OrderBy(x => x.CreatedAtUtc).First().SetPrimary(true);
        }

        UpdatedAtUtc = now;
    }

    private static string NormalizeCurrency(string currency)
    {
        if (string.IsNullOrWhiteSpace(currency))
        {
            throw new ArgumentException("Currency is required.", nameof(currency));
        }

        var value = currency.Trim().ToUpperInvariant();
        if (value.Length != 3 || value.Any(c => c is < 'A' or > 'Z'))
        {
            throw new ArgumentException("Currency must be a three-letter ISO-style code.", nameof(currency));
        }

        return value;
    }
}
