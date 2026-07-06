using KantinPOS.Domain.Catalog;
using KantinPOS.Domain.Inventory;

namespace KantinPOS.Domain.Tests;

public sealed class CatalogInventoryTests
{
    [Fact] public void Category_trims_name() { var c = new Category(" İçecek ", null, DateTimeOffset.UtcNow); Assert.Equal("İçecek", c.Name); Assert.True(c.IsActive); }
    [Fact] public void Product_rejects_negative_prices() => Assert.Throws<ArgumentOutOfRangeException>(() => new Product(null, null, "Kola", null, -1, 1, "TRY", 10, false, DateTimeOffset.UtcNow));
    [Fact] public void Product_rejects_invalid_tax() => Assert.Throws<ArgumentOutOfRangeException>(() => new Product(null, null, "Kola", null, 1, 1, "TRY", 101, false, DateTimeOffset.UtcNow));
    [Fact] public void Barcode_preserves_leading_zeroes() { var b = new ProductBarcode(Guid.NewGuid(), " 001234 ", true, DateTimeOffset.UtcNow); Assert.Equal("001234", b.Barcode); }
    [Fact] public void Repeated_stock_intake_line_increments_quantity() { var s = new StockIntake(null, null, DateTimeOffset.UtcNow); var id = Guid.NewGuid(); s.AddOrIncrement(id, 1); s.AddOrIncrement(id, 1); Assert.Equal(2, s.Lines.Single().Quantity); }
    [Fact] public void Cancelled_intake_cannot_confirm() { var s = new StockIntake(null, null, DateTimeOffset.UtcNow); s.AddOrIncrement(Guid.NewGuid(), 1); s.Cancel(DateTimeOffset.UtcNow); Assert.Throws<InvalidOperationException>(() => s.Confirm(DateTimeOffset.UtcNow)); }
}
