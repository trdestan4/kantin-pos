namespace KantinPOS.Client.Barcode;
public interface IBarcodeInputService { string Normalize(string raw); }
public sealed class BarcodeInputService : IBarcodeInputService { public string Normalize(string raw) => string.IsNullOrWhiteSpace(raw) ? string.Empty : raw.Trim(); }
