using KantinPOS.Domain.Money;

namespace KantinPOS.Domain.Payments;

public enum PaymentState { Created, SentToTerminal, WaitingForCard, Processing, Approved, Declined, Cancelled, Timeout, Unknown, ReconciliationRequired }

public sealed record PaymentAttemptId
{
    public Guid Value { get; }
    public PaymentAttemptId(Guid value) { if (value == Guid.Empty) throw new ArgumentException("Payment attempt id cannot be empty.", nameof(value)); Value = value; }
    public static PaymentAttemptId New() => new(Guid.NewGuid());
}

public sealed record IdempotencyKey
{
    public string Value { get; }
    public IdempotencyKey(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("Idempotency key is required.", nameof(value));
        Value = value.Trim();
    }
}

public sealed record PaymentRequest(PaymentAttemptId AttemptId, IdempotencyKey IdempotencyKey, Money Amount, string? TerminalId = null, string? OrderReference = null);
public sealed record PaymentResult(PaymentAttemptId AttemptId, PaymentState State, Money Amount, string? TerminalReference, string? ProviderReference, string? Message)
{
    public bool RequiresReconciliation => State is PaymentState.Unknown or PaymentState.Timeout or PaymentState.ReconciliationRequired;
}
