using System.Windows;
using KantinPOS.Client.Api;
using KantinPOS.Client.Barcode;
using KantinPOS.Client.Infrastructure;
using KantinPOS.Client.Navigation;
using KantinPOS.Client.Services;
using KantinPOS.Client.ViewModels;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
namespace KantinPOS.Client;
public partial class App : Application
{
    private IHost? _host;
    protected override async void OnStartup(StartupEventArgs e)
    {
        _host = Host.CreateDefaultBuilder(e.Args).ConfigureAppConfiguration(c => c.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)).ConfigureServices((ctx, services) =>
        {
            var baseUrl = ctx.Configuration["KantinPOS:ServerBaseUrl"] ?? "http://localhost:5000";
            services.AddHttpClient<ServerConnectionStatusService>(c => c.BaseAddress = new Uri(baseUrl));
            services.AddHttpClient<ICategoryApiClient, CategoryApiClient>(c => c.BaseAddress = new Uri(baseUrl));
            services.AddHttpClient<IProductApiClient, ProductApiClient>(c => c.BaseAddress = new Uri(baseUrl));
            services.AddHttpClient<IInventoryApiClient, InventoryApiClient>(c => c.BaseAddress = new Uri(baseUrl));
            services.AddHttpClient<IStockIntakeApiClient, StockIntakeApiClient>(c => c.BaseAddress = new Uri(baseUrl));
            services.AddSingleton<IBarcodeInputService, BarcodeInputService>();
            services.AddSingleton<IUiDispatcher>(_ => new WpfUiDispatcher(Dispatcher));
            services.AddSingleton<INavigationService, NavigationService>();
            services.AddSingleton<MainViewModel>(); services.AddSingleton<DashboardViewModel>(); services.AddSingleton<PosViewModel>(); services.AddSingleton<ProductsViewModel>(); services.AddSingleton<InventoryViewModel>(); services.AddSingleton<StockIntakeViewModel>(); services.AddSingleton<ReportsViewModel>(); services.AddSingleton<SettingsViewModel>();
            services.AddSingleton<MainWindow>();
        }).Build();
        await _host.StartAsync(); _host.Services.GetRequiredService<MainWindow>().Show(); base.OnStartup(e);
    }
    protected override async void OnExit(ExitEventArgs e) { if (_host is not null) { await _host.StopAsync(); _host.Dispose(); } base.OnExit(e); }
}
