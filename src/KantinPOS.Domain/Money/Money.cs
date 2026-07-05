using System.Text.RegularExpressions;

namespace KantinPOS.Domain.Money;

public sealed record Money
{
    public const int Scale = 2;
    public static MidpointRounding RoundingPolicy => MidpointRounding.AwayFromZero;
    private static readonly Regex CurrencyPattern = new("^[A-Z]{3}$", RegexOptions.Compiled);
    public decimal Amount { get; }
    public string Currency { get; }
    public Money(decimal amount, string currency)
    {
        if (string.IsNullOrWhiteSpace(currency)) throw new ArgumentException("Currency is required.", nameof(currency));
        var normalized = currency.Trim().ToUpperInvariant();
        if (!CurrencyPattern.IsMatch(normalized)) throw new ArgumentException("Currency must be a three-letter ISO-style code.", nameof(currency));
        Amount = decimal.Round(amount, Scale, RoundingPolicy);
        Currency = normalized;
    }
    public Money Add(Money other) { EnsureSameCurrency(other); return new Money(Amount + other.Amount, Currency); }
    public Money Subtract(Money other) { EnsureSameCurrency(other); return new Money(Amount - other.Amount, Currency); }
    private void EnsureSameCurrency(Money other) { ArgumentNullException.ThrowIfNull(other); if (Currency != other.Currency) throw new InvalidOperationException("Cross-currency arithmetic is not allowed."); }
}
