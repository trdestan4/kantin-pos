using KantinPOS.DeviceAdapters.Payments; using KantinPOS.DeviceAdapters.Receipts; using KantinPOS.Domain.Money; using KantinPOS.Domain.Payments; using KantinPOS.Application.Receipts;
namespace KantinPOS.DeviceAdapter.Tests;
public sealed class MockPaymentTerminalTests
{
 static PaymentRequest Req()=>new(PaymentAttemptId.New(), new IdempotencyKey(Guid.NewGuid().ToString("N")), new Money(10,"TRY"));
 [Theory][InlineData(PaymentState.Approved)][InlineData(PaymentState.Declined)][InlineData(PaymentState.Cancelled)][InlineData(PaymentState.Timeout)][InlineData(PaymentState.Unknown)] public async Task Supports_outcomes(PaymentState s){ var t=new MockPaymentTerminal{ControlledOutcome=s}; var r=await t.StartPaymentAsync(Req(),CancellationToken.None); Assert.Equal(s,r.State); Assert.NotNull(r.TerminalReference); }
 [Fact] public async Task Respects_cancellation(){ var t=new MockPaymentTerminal(); using var cts=new CancellationTokenSource(); cts.Cancel(); await Assert.ThrowsAsync<OperationCanceledException>(()=>t.StartPaymentAsync(Req(),cts.Token)); }
 [Fact] public async Task Approved_is_not_overwritten_by_cancel(){ var t=new MockPaymentTerminal{ControlledOutcome=PaymentState.Approved}; var r=await t.StartPaymentAsync(Req(),CancellationToken.None); var c=await t.CancelPaymentAsync(r.AttemptId,CancellationToken.None); Assert.Equal(PaymentState.Approved,c.State); }
 [Fact] public async Task Unknown_reconciliation_is_explicit(){ var t=new MockPaymentTerminal{ControlledOutcome=PaymentState.Unknown}; var r=await t.StartPaymentAsync(Req(),CancellationToken.None); var rec=await t.ReconcileAsync(r.AttemptId,CancellationToken.None); Assert.Equal(PaymentState.ReconciliationRequired,rec.State); Assert.True(rec.RequiresReconciliation); }
 [Fact] public async Task Mock_printer_returns_job_result(){ var p=new MockReceiptPrinter(); var r=await p.PrintAsync(new ReceiptDocument("R1",DateTimeOffset.UtcNow,["line"],"not fiscal"),CancellationToken.None); Assert.True(r.Succeeded); Assert.NotNull(r.JobId); }
}
