namespace KantinPOS.Application.Receipts;
public sealed record ReceiptDocument(string ReceiptNumber, DateTimeOffset CreatedUtc, IReadOnlyList<string> Lines, string Footer);
public sealed record PrintJobResult(bool Succeeded, string? JobId, string Message);
public interface IReceiptFormatter { ReceiptDocument Format(string receiptNumber, IReadOnlyList<string> lines); }
public interface IReceiptPrinter { Task<PrintJobResult> PrintAsync(ReceiptDocument document, CancellationToken cancellationToken); }
public interface IPrintJobService { Task<PrintJobResult> PrintAsync(ReceiptDocument document, CancellationToken cancellationToken); }
