using System.Collections.ObjectModel;
using System.Windows.Input;
using KantinPOS.Client.Api;
using KantinPOS.Client.Barcode;
using KantinPOS.Client.Commands;
using KantinPOS.Contracts.Catalog;
using KantinPOS.Contracts.Inventory;

namespace KantinPOS.Client.ViewModels;

public class PageViewModel(string title, string description) : ViewModelBase
{
    public string Title { get; } = title;
    public string Description { get; protected set; } = description;
}
public sealed class DashboardViewModel() : PageViewModel("Dashboard", "LAN-first KantinPOS operational dashboard.");
public sealed class PosViewModel() : PageViewModel("POS Satış", "Sales workflows are intentionally not implemented in Phase 2.");
public sealed class ProductsViewModel : PageViewModel
{
    private readonly IProductApiClient _products; private string? _search; private string? _error; private bool _isLoading;
    public ProductsViewModel(IProductApiClient products) : base("Ürünler", "Sunucudan gelen gerçek ürün, barkod ve stok özeti listesi.") { _products = products; RefreshCommand = new AsyncRelayCommand(RefreshAsync); }
    public ObservableCollection<ProductSummaryDto> Items { get; } = new(); public ICommand RefreshCommand { get; }
    public string? Search { get => _search; set { _search = value; OnPropertyChanged(); } }
    public string? Error { get => _error; private set { _error = value; OnPropertyChanged(); } }
    public bool IsLoading { get => _isLoading; private set { _isLoading = value; OnPropertyChanged(); } }
    private async Task RefreshAsync() { IsLoading = true; Error = null; try { Items.Clear(); var page = await _products.GetProductsAsync(Search, CancellationToken.None); foreach (var item in page?.Items ?? []) Items.Add(item); Description = Items.Count == 0 ? "Ürün bulunamadı." : $"{Items.Count} ürün yüklendi."; OnPropertyChanged(nameof(Description)); } catch (HttpRequestException ex) { Error = $"Sunucuya ulaşılamadı: {ex.Message}"; } finally { IsLoading = false; } }
}
public sealed class InventoryViewModel : PageViewModel
{
    private readonly IInventoryApiClient _inventory; private string? _search; private string? _error; private bool _isLoading;
    public InventoryViewModel(IInventoryApiClient inventory) : base("Envanter", "Ürün adı, SKU, birincil barkod, miktar ve son güncelleme sunucudan okunur.") { _inventory = inventory; RefreshCommand = new AsyncRelayCommand(RefreshAsync); }
    public ObservableCollection<InventoryItemDto> Items { get; } = new(); public ICommand RefreshCommand { get; }
    public string? Search { get => _search; set { _search = value; OnPropertyChanged(); } }
    public string? Error { get => _error; private set { _error = value; OnPropertyChanged(); } }
    public bool IsLoading { get => _isLoading; private set { _isLoading = value; OnPropertyChanged(); } }
    private async Task RefreshAsync() { IsLoading = true; Error = null; try { Items.Clear(); var page = await _inventory.GetInventoryAsync(Search, CancellationToken.None); foreach (var item in page?.Items ?? []) Items.Add(item); Description = Items.Count == 0 ? "Stok kaydı bulunamadı." : $"{Items.Count} stok satırı yüklendi."; OnPropertyChanged(nameof(Description)); } catch (HttpRequestException ex) { Error = $"Sunucuya ulaşılamadı: {ex.Message}"; } finally { IsLoading = false; } }
}
public sealed class StockIntakeViewModel : PageViewModel
{
    private readonly IStockIntakeApiClient _client; private readonly IBarcodeInputService _barcodeInput; private StockIntakeDto? _draft; private string? _barcode; private string? _error; private bool _isBusy;
    public StockIntakeViewModel(IStockIntakeApiClient client, IBarcodeInputService barcodeInput) : base("Stok Girişi", "Barkod okut, taslak satırlarını düzenle ve sunucuda atomik onayla.") { _client = client; _barcodeInput = barcodeInput; StartDraftCommand = new AsyncRelayCommand(StartDraftAsync); ScanCommand = new AsyncRelayCommand(ScanAsync, () => Draft is not null && !IsBusy); ConfirmCommand = new AsyncRelayCommand(ConfirmAsync, () => Draft is not null && !IsBusy); }
    public ObservableCollection<StockIntakeLineDto> Lines { get; } = new(); public ICommand StartDraftCommand { get; } public ICommand ScanCommand { get; } public ICommand ConfirmCommand { get; }
    public StockIntakeDto? Draft { get => _draft; private set { _draft = value; OnPropertyChanged(); } }
    public string? Barcode { get => _barcode; set { _barcode = value; OnPropertyChanged(); } }
    public string? Error { get => _error; private set { _error = value; OnPropertyChanged(); } }
    public bool IsBusy { get => _isBusy; private set { _isBusy = value; OnPropertyChanged(); } }
    private async Task StartDraftAsync() { IsBusy = true; Error = null; try { Apply(await _client.CreateDraftAsync(CancellationToken.None)); } catch (HttpRequestException ex) { Error = $"Taslak oluşturulamadı: {ex.Message}"; } finally { IsBusy = false; } }
    private async Task ScanAsync() { var code = _barcodeInput.Normalize(Barcode ?? string.Empty); if (string.IsNullOrEmpty(code)) return; IsBusy = true; Error = null; try { Apply(await _client.ScanAsync(Draft!.Id, code, CancellationToken.None)); Barcode = string.Empty; } catch (HttpRequestException ex) { Error = $"Barkod işlenemedi: {ex.Message}"; } finally { IsBusy = false; } }
    private async Task ConfirmAsync() { IsBusy = true; Error = null; try { Apply(await _client.ConfirmAsync(Draft!.Id, CancellationToken.None)); } catch (HttpRequestException ex) { Error = $"Onay başarısız: {ex.Message}"; } finally { IsBusy = false; } }
    private void Apply(StockIntakeDto? dto) { if (dto is null) return; Draft = dto; Lines.Clear(); foreach (var line in dto.Lines) Lines.Add(line); Description = $"Taslak/fiş {dto.Id} durumu: {dto.Status}"; OnPropertyChanged(nameof(Description)); }
}
public sealed class ReportsViewModel() : PageViewModel("Raporlar", "Reporting remains outside Phase 2.");
public sealed class SettingsViewModel() : PageViewModel("Ayarlar", "Local server URL and deployment settings will be expanded in future phases.");
