namespace KantinPOS.Client.Barcode;

public interface IBarcodeInputService
{
    string Normalize(string raw);
    bool IsSubmitKey(string keyName);
}

public sealed class BarcodeInputService : IBarcodeInputService
{
    public string Normalize(string raw) => string.IsNullOrWhiteSpace(raw) ? string.Empty : raw.Trim();
    public bool IsSubmitKey(string keyName) => string.Equals(keyName, "Enter", StringComparison.OrdinalIgnoreCase) || string.Equals(keyName, "Return", StringComparison.OrdinalIgnoreCase);
}
