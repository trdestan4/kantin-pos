using KantinPOS.Application.Payments;
using KantinPOS.Application.Receipts;
using KantinPOS.DeviceAdapters.Payments;
using KantinPOS.DeviceAdapters.Receipts;
using Microsoft.Extensions.DependencyInjection;
namespace KantinPOS.DeviceAdapters;
public static class DependencyInjection
{
    public static IServiceCollection AddKantinDeviceAdapters(this IServiceCollection services) => services.AddSingleton<MockPaymentTerminal>().AddSingleton<IPaymentTerminalFactory, MockPaymentTerminalFactory>().AddSingleton<IReceiptPrinter, MockReceiptPrinter>();
}
