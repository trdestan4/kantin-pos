using KantinPOS.Application.Receipts;
namespace KantinPOS.DeviceAdapters.Receipts;
public sealed class MockReceiptPrinter : IReceiptPrinter
{
    public Task<PrintJobResult> PrintAsync(ReceiptDocument document, CancellationToken cancellationToken)
    { cancellationToken.ThrowIfCancellationRequested(); return Task.FromResult(new PrintJobResult(true, $"MOCK-PRINT-{Guid.NewGuid():N}", "Mock print completed; no fiscal or physical printer action was performed.")); }
}
