using KantinPOS.Application.Payments; using KantinPOS.Domain.Payments; using System.Reflection;
namespace KantinPOS.Application.Tests;
public sealed class PaymentTerminalContractTests
{
 [Theory][InlineData("StartPaymentAsync")][InlineData("GetPaymentStatusAsync")][InlineData("CancelPaymentAsync")][InlineData("ReconcileAsync")]
 public void Contract_methods_accept_cancellation_token(string name){ var m=typeof(IPaymentTerminal).GetMethods().Single(x=>x.Name==name); Assert.Equal(typeof(CancellationToken), m.GetParameters().Last().ParameterType); Assert.True(typeof(Task<PaymentResult>).IsAssignableFrom(m.ReturnType)); }
}
