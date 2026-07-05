namespace KantinPOS.Client.ViewModels;
public class PageViewModel(string title, string description) : ViewModelBase { public string Title { get; } = title; public string Description { get; } = description; }
public sealed class DashboardViewModel() : PageViewModel("Dashboard", "Phase 1 dashboard placeholder. Real operational summaries will be added in a future phase.");
public sealed class PosViewModel() : PageViewModel("POS Satış", "Phase 1 placeholder. Sales workflows are not implemented yet.");
public sealed class ProductsViewModel() : PageViewModel("Ürünler", "Phase 1 placeholder. Product and barcode management are not implemented yet.");
public sealed class InventoryViewModel() : PageViewModel("Envanter", "Phase 1 placeholder. Real inventory tracking is not implemented yet.");
public sealed class StockIntakeViewModel() : PageViewModel("Stok Girişi", "Phase 1 placeholder. Stock intake is not implemented yet.");
public sealed class ReportsViewModel() : PageViewModel("Raporlar", "Phase 1 placeholder. Reporting is not implemented yet.");
public sealed class SettingsViewModel() : PageViewModel("Ayarlar", "Phase 1 placeholder. Configuration screens will be expanded in future phases.");
