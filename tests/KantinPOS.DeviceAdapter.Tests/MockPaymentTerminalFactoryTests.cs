using KantinPOS.Application.Payments;
using KantinPOS.DeviceAdapters;
using KantinPOS.DeviceAdapters.Payments;
using KantinPOS.Domain.Money;
using KantinPOS.Domain.Payments;
using Microsoft.Extensions.DependencyInjection;

namespace KantinPOS.DeviceAdapter.Tests;

public sealed class MockPaymentTerminalFactoryTests
{
    [Fact]
    public async Task Factory_uses_di_managed_terminal_instance()
    {
        var services = new ServiceCollection().AddKantinDeviceAdapters().BuildServiceProvider();
        var terminal = services.GetRequiredService<MockPaymentTerminal>();
        terminal.ControlledOutcome = PaymentState.Declined;
        var factory = services.GetRequiredService<IPaymentTerminalFactory>();
        var created = factory.Create("mock-1");
        var result = await created.StartPaymentAsync(new PaymentRequest(PaymentAttemptId.New(), new IdempotencyKey(Guid.NewGuid().ToString("N")), new Money(1m, "TRY")), CancellationToken.None);
        Assert.Same(terminal, created);
        Assert.Equal(PaymentState.Declined, result.State);
    }
}
