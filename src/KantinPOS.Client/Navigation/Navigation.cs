using KantinPOS.Client.ViewModels;
namespace KantinPOS.Client.Navigation;
public sealed record NavigationItem(string Title, PageViewModel ViewModel);
public interface INavigationService { IReadOnlyList<NavigationItem> Items { get; } PageViewModel Current { get; } void NavigateTo(NavigationItem item); event EventHandler? Navigated; }
public sealed class NavigationService : INavigationService
{
    public IReadOnlyList<NavigationItem> Items { get; } public PageViewModel Current { get; private set; } public event EventHandler? Navigated;
    public NavigationService(DashboardViewModel d, PosViewModel p, ProductsViewModel pr, InventoryViewModel i, StockIntakeViewModel s, ReportsViewModel r, SettingsViewModel se){ Items=[new("Dashboard",d),new("POS Satış",p),new("Ürünler",pr),new("Envanter",i),new("Stok Girişi",s),new("Raporlar",r),new("Ayarlar",se)]; Current=d; }
    public void NavigateTo(NavigationItem item){ Current=item.ViewModel; Navigated?.Invoke(this,EventArgs.Empty); }
}
