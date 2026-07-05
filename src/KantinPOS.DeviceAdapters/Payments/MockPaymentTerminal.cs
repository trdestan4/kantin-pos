using System.Collections.Concurrent;
using KantinPOS.Application.Payments;
using KantinPOS.Domain.Money;
using KantinPOS.Domain.Payments;
namespace KantinPOS.DeviceAdapters.Payments;
public sealed class MockPaymentTerminal : IPaymentTerminal
{
    private readonly ConcurrentDictionary<PaymentAttemptId, PaymentResult> _attempts = new();
    public PaymentState ControlledOutcome { get; set; } = PaymentState.Approved;
    public Task<PaymentResult> StartPaymentAsync(PaymentRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var state = ControlledOutcome is PaymentState.Approved or PaymentState.Declined or PaymentState.Cancelled or PaymentState.Timeout or PaymentState.Unknown ? ControlledOutcome : PaymentState.Unknown;
        var result = new PaymentResult(request.AttemptId, state, request.Amount, $"MOCK-{request.AttemptId.Value:N}", $"PROVIDER-{request.AttemptId.Value:N}", $"Mock outcome: {state}");
        _attempts[request.AttemptId] = result; return Task.FromResult(result);
    }
    public Task<PaymentResult> GetPaymentStatusAsync(PaymentAttemptId attemptId, CancellationToken cancellationToken)
    { cancellationToken.ThrowIfCancellationRequested(); return Task.FromResult(_attempts.TryGetValue(attemptId, out var r) ? r : Unknown(attemptId)); }
    public Task<PaymentResult> CancelPaymentAsync(PaymentAttemptId attemptId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_attempts.AddOrUpdate(attemptId, Unknown(attemptId), (_, existing) => existing.State == PaymentState.Approved ? existing : existing with { State = PaymentState.Cancelled, Message = "Mock payment cancelled." }));
    }
    public Task<PaymentResult> ReconcileAsync(PaymentAttemptId attemptId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_attempts.AddOrUpdate(attemptId, Unknown(attemptId) with { State = PaymentState.ReconciliationRequired }, (_, existing) => existing.RequiresReconciliation ? existing with { State = PaymentState.ReconciliationRequired, Message = "Manual reconciliation required for uncertain mock payment." } : existing));
    }
    private static PaymentResult Unknown(PaymentAttemptId id) => new(id, PaymentState.Unknown, new Money(0m, "TRY"), null, null, "Attempt is unknown to mock terminal.");
}
public sealed class MockPaymentTerminalFactory : IPaymentTerminalFactory
{
    private readonly MockPaymentTerminal _terminal = new();
    public IPaymentTerminal Create(string terminalId) => _terminal;
}
