using KantinPOS.Domain.Payments;
namespace KantinPOS.Application.Payments;
public interface IPaymentTerminal
{
    Task<PaymentResult> StartPaymentAsync(PaymentRequest request, CancellationToken cancellationToken);
    Task<PaymentResult> GetPaymentStatusAsync(PaymentAttemptId attemptId, CancellationToken cancellationToken);
    Task<PaymentResult> CancelPaymentAsync(PaymentAttemptId attemptId, CancellationToken cancellationToken);
    Task<PaymentResult> ReconcileAsync(PaymentAttemptId attemptId, CancellationToken cancellationToken);
}
public interface IPaymentTerminalFactory { IPaymentTerminal Create(string terminalId); }
public interface IPaymentTransactionService
{
    Task<PaymentResult> StartAsync(PaymentRequest request, CancellationToken cancellationToken);
    Task<PaymentResult> ReconcileAsync(PaymentAttemptId attemptId, CancellationToken cancellationToken);
}
