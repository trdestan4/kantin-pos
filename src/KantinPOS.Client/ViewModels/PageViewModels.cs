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

public sealed class ProductEditorViewModel : ViewModelBase
{
    public Guid? Id { get; private set; }
    public Guid? CategoryId { get; set; }
    public string? Sku { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal PurchasePrice { get; set; }
    public decimal SalePrice { get; set; }
    public string Currency { get; set; } = "TRY";
    public decimal TaxRate { get; set; }
    public bool AllowNegativeStock { get; set; }
    public bool IsActive { get; set; } = true;
    public string? ValidationMessage { get; private set; }

    public void Load(ProductDto product)
    {
        Id = product.Id;
        CategoryId = product.CategoryId;
        Sku = product.Sku;
        Name = product.Name;
        Description = product.Description;
        PurchasePrice = product.PurchasePrice;
        SalePrice = product.SalePrice;
        Currency = product.Currency;
        TaxRate = product.TaxRate;
        AllowNegativeStock = product.AllowNegativeStock;
        IsActive = product.IsActive;
    }

    public bool Validate()
    {
        ValidationMessage = null;
        if (string.IsNullOrWhiteSpace(Name))
        {
            ValidationMessage = "Ürün adı zorunludur.";
        }
        else if (PurchasePrice < 0m)
        {
            ValidationMessage = "Alış fiyatı negatif olamaz.";
        }
        else if (SalePrice < 0m)
        {
            ValidationMessage = "Satış fiyatı negatif olamaz.";
        }
        else if (Currency.Trim().Length != 3)
        {
            ValidationMessage = "Para birimi üç harfli olmalıdır.";
        }
        else if (TaxRate is < 0m or > 100m)
        {
            ValidationMessage = "Vergi oranı 0 ile 100 arasında olmalıdır.";
        }

        OnPropertyChanged(nameof(ValidationMessage));
        return ValidationMessage is null;
    }

    public CreateProductRequest ToCreateRequest()
        => new(CategoryId, Sku, Name, Description, PurchasePrice, SalePrice, Currency, TaxRate, AllowNegativeStock);

    public UpdateProductRequest ToUpdateRequest()
        => new(CategoryId, Sku, Name, Description, PurchasePrice, SalePrice, Currency, TaxRate, IsActive, AllowNegativeStock);
}

public sealed class ProductsViewModel : PageViewModel
{
    private readonly IProductApiClient _products;
    private readonly ICategoryApiClient _categories;
    private string? _search;
    private string? _error;
    private bool _isLoading;
    private ProductSummaryDto? _selectedProduct;
    private ProductDto? _selectedDetails;
    private string? _newBarcode;

    public ProductsViewModel(IProductApiClient products, ICategoryApiClient categories)
        : base("Ürünler", "Gerçek ürün, kategori, barkod ve stok yönetimi.")
    {
        _products = products;
        _categories = categories;
        Editor = new ProductEditorViewModel();
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        NewProductCommand = new RelayCommand(_ => NewProduct());
        EditProductCommand = new AsyncRelayCommand(EditSelectedAsync, () => SelectedProduct is not null);
        SaveProductCommand = new AsyncRelayCommand(SaveProductAsync, () => !IsLoading);
        ActivateCommand = new AsyncRelayCommand(() => SetActiveAsync(true), () => SelectedDetails is not null && !SelectedDetails.IsActive);
        DeactivateCommand = new AsyncRelayCommand(() => SetActiveAsync(false), () => SelectedDetails is not null && SelectedDetails.IsActive);
        AddBarcodeCommand = new AsyncRelayCommand(AddBarcodeAsync, () => SelectedDetails is not null && !string.IsNullOrWhiteSpace(NewBarcode));
        RemoveBarcodeCommand = new AsyncRelayCommand(RemoveBarcodeAsync, parameter => SelectedDetails is not null && parameter is ProductBarcodeDto);
        MakePrimaryBarcodeCommand = new AsyncRelayCommand(MakePrimaryBarcodeAsync, parameter => SelectedDetails is not null && parameter is ProductBarcodeDto barcode && !barcode.IsPrimary);
    }

    public ObservableCollection<ProductSummaryDto> Items { get; } = new();
    public ObservableCollection<CategoryDto> Categories { get; } = new();
    public ObservableCollection<ProductBarcodeDto> Barcodes { get; } = new();
    public ProductEditorViewModel Editor { get; }
    public ICommand RefreshCommand { get; }
    public ICommand NewProductCommand { get; }
    public ICommand EditProductCommand { get; }
    public ICommand SaveProductCommand { get; }
    public ICommand ActivateCommand { get; }
    public ICommand DeactivateCommand { get; }
    public ICommand AddBarcodeCommand { get; }
    public ICommand RemoveBarcodeCommand { get; }
    public ICommand MakePrimaryBarcodeCommand { get; }

    public string? Search { get => _search; set { _search = value; OnPropertyChanged(); } }
    public string? Error { get => _error; private set { _error = value; OnPropertyChanged(); } }
    public bool IsLoading { get => _isLoading; private set { _isLoading = value; OnPropertyChanged(); } }
    public ProductSummaryDto? SelectedProduct { get => _selectedProduct; set { _selectedProduct = value; OnPropertyChanged(); } }
    public ProductDto? SelectedDetails { get => _selectedDetails; private set { _selectedDetails = value; OnPropertyChanged(); } }
    public string? NewBarcode { get => _newBarcode; set { _newBarcode = value; OnPropertyChanged(); } }

    private async Task RefreshAsync()
    {
        await RunAsync(async () =>
        {
            Items.Clear();
            Categories.Clear();
            foreach (var category in await _categories.GetCategoriesAsync(CancellationToken.None))
            {
                Categories.Add(category);
            }

            var page = await _products.GetProductsAsync(Search, null, null, CancellationToken.None);
            foreach (var item in page?.Items ?? [])
            {
                Items.Add(item);
            }

            Description = Items.Count == 0 ? "Ürün bulunamadı." : $"{Items.Count} ürün yüklendi.";
            OnPropertyChanged(nameof(Description));
        });
    }

    private void NewProduct()
    {
        SelectedDetails = null;
        Barcodes.Clear();
        Editor.Load(new ProductDto(Guid.Empty, null, null, null, string.Empty, null, 0m, 0m, "TRY", 0m, true, false, 0m, null, [], DateTimeOffset.UtcNow, DateTimeOffset.UtcNow));
    }

    private async Task EditSelectedAsync()
    {
        if (SelectedProduct is null)
        {
            return;
        }

        await RunAsync(async () => ApplyDetails(await _products.GetProductAsync(SelectedProduct.Id, CancellationToken.None)));
    }

    private async Task SaveProductAsync()
    {
        if (!Editor.Validate())
        {
            return;
        }

        await RunAsync(async () =>
        {
            var saved = Editor.Id is null || Editor.Id == Guid.Empty
                ? await _products.CreateProductAsync(Editor.ToCreateRequest(), CancellationToken.None)
                : await _products.UpdateProductAsync(Editor.Id.Value, Editor.ToUpdateRequest(), CancellationToken.None);
            ApplyDetails(saved);
            await RefreshAsync();
        });
    }

    private async Task SetActiveAsync(bool active)
    {
        if (SelectedDetails is null)
        {
            return;
        }

        await RunAsync(async () =>
        {
            var request = new UpdateProductRequest(
                SelectedDetails.CategoryId,
                SelectedDetails.Sku,
                SelectedDetails.Name,
                SelectedDetails.Description,
                SelectedDetails.PurchasePrice,
                SelectedDetails.SalePrice,
                SelectedDetails.Currency,
                SelectedDetails.TaxRate,
                active,
                SelectedDetails.AllowNegativeStock);
            ApplyDetails(await _products.UpdateProductAsync(SelectedDetails.Id, request, CancellationToken.None));
            await RefreshAsync();
        });
    }

    private async Task AddBarcodeAsync()
    {
        if (SelectedDetails is null || string.IsNullOrWhiteSpace(NewBarcode))
        {
            return;
        }

        await RunAsync(async () =>
        {
            await _products.AddBarcodeAsync(SelectedDetails.Id, new AddBarcodeRequest(NewBarcode, Barcodes.Count == 0), CancellationToken.None);
            NewBarcode = string.Empty;
            OnPropertyChanged(nameof(NewBarcode));
            ApplyDetails(await _products.GetProductAsync(SelectedDetails.Id, CancellationToken.None));
        });
    }

    private async Task RemoveBarcodeAsync(object? parameter)
    {
        if (SelectedDetails is null || parameter is not ProductBarcodeDto barcode)
        {
            return;
        }

        await RunAsync(async () => ApplyDetails(await _products.DeleteBarcodeAsync(SelectedDetails.Id, barcode.Id, CancellationToken.None)));
    }

    private async Task MakePrimaryBarcodeAsync(object? parameter)
    {
        if (SelectedDetails is null || parameter is not ProductBarcodeDto barcode)
        {
            return;
        }

        await RunAsync(async () => ApplyDetails(await _products.MakeBarcodePrimaryAsync(SelectedDetails.Id, barcode.Id, CancellationToken.None)));
    }

    private void ApplyDetails(ProductDto product)
    {
        SelectedDetails = product;
        Editor.Load(product);
        Barcodes.Clear();
        foreach (var barcode in product.Barcodes)
        {
            Barcodes.Add(barcode);
        }
    }

    private async Task RunAsync(Func<Task> operation)
    {
        IsLoading = true;
        Error = null;
        try
        {
            await operation();
        }
        catch (ApiClientException ex)
        {
            Error = ex.ErrorCode switch
            {
                "DuplicateBarcode" => "Bu barkod zaten kayıtlı.",
                "DuplicateProduct" => "Bu SKU ile ürün zaten var.",
                "CategoryNotFound" => "Kategori bulunamadı.",
                "CategoryInactive" => "Pasif kategori ürüne atanamaz.",
                _ => ex.Message
            };
        }
        catch (HttpRequestException)
        {
            Error = "Sunucuya ulaşılamadı.";
        }
        finally
        {
            IsLoading = false;
        }
    }
}

public sealed class InventoryViewModel : PageViewModel
{
    private readonly IInventoryApiClient _inventory;
    private string? _search;
    private string? _error;
    private bool _isLoading;

    public InventoryViewModel(IInventoryApiClient inventory)
        : base("Envanter", "Ürün adı, SKU, birincil barkod, miktar ve son güncelleme sunucudan okunur.")
    {
        _inventory = inventory;
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
    }

    public ObservableCollection<InventoryItemDto> Items { get; } = new();
    public ICommand RefreshCommand { get; }
    public string? Search { get => _search; set { _search = value; OnPropertyChanged(); } }
    public string? Error { get => _error; private set { _error = value; OnPropertyChanged(); } }
    public bool IsLoading { get => _isLoading; private set { _isLoading = value; OnPropertyChanged(); } }

    private async Task RefreshAsync()
    {
        IsLoading = true;
        Error = null;
        try
        {
            Items.Clear();
            var page = await _inventory.GetInventoryAsync(Search, CancellationToken.None);
            foreach (var item in page?.Items ?? [])
            {
                Items.Add(item);
            }

            Description = Items.Count == 0 ? "Stok kaydı bulunamadı." : $"{Items.Count} stok satırı yüklendi.";
            OnPropertyChanged(nameof(Description));
        }
        catch (HttpRequestException)
        {
            Error = "Sunucuya ulaşılamadı.";
        }
        finally
        {
            IsLoading = false;
        }
    }
}

public sealed class StockIntakeViewModel : PageViewModel
{
    private readonly IStockIntakeApiClient _client;
    private readonly IBarcodeInputService _barcodeInput;
    private StockIntakeDto? _draft;
    private StockIntakeLineDto? _selectedLine;
    private string? _barcode;
    private string? _error;
    private bool _isBusy;
    private bool _shouldFocusBarcode;

    public StockIntakeViewModel(IStockIntakeApiClient client, IBarcodeInputService barcodeInput)
        : base("Stok Girişi", "Barkod okut, taslak satırlarını düzenle ve sunucuda atomik onayla.")
    {
        _client = client;
        _barcodeInput = barcodeInput;
        StartDraftCommand = new AsyncRelayCommand(StartDraftAsync);
        ScanCommand = new AsyncRelayCommand(ScanAsync, () => Draft is not null && !IsBusy);
        IncrementCommand = new AsyncRelayCommand(IncrementAsync, () => SelectedLine is not null && Draft is not null && !IsBusy);
        DecrementCommand = new AsyncRelayCommand(DecrementAsync, () => SelectedLine is not null && Draft is not null && !IsBusy);
        RemoveLineCommand = new AsyncRelayCommand(RemoveLineAsync, () => SelectedLine is not null && Draft is not null && !IsBusy);
        ClearAllCommand = new AsyncRelayCommand(ClearAllAsync, () => Draft is not null && Lines.Count > 0 && !IsBusy);
        CancelCommand = new AsyncRelayCommand(CancelAsync, () => Draft is not null && !IsBusy);
        ConfirmCommand = new AsyncRelayCommand(ConfirmAsync, () => Draft is not null && Lines.Count > 0 && !IsBusy);
    }

    public ObservableCollection<StockIntakeLineDto> Lines { get; } = new();
    public ICommand StartDraftCommand { get; }
    public ICommand ScanCommand { get; }
    public ICommand IncrementCommand { get; }
    public ICommand DecrementCommand { get; }
    public ICommand RemoveLineCommand { get; }
    public ICommand ClearAllCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand ConfirmCommand { get; }
    public StockIntakeDto? Draft { get => _draft; private set { _draft = value; OnPropertyChanged(); } }
    public StockIntakeLineDto? SelectedLine { get => _selectedLine; set { _selectedLine = value; OnPropertyChanged(); } }
    public string? Barcode { get => _barcode; set { _barcode = value; OnPropertyChanged(); } }
    public string? Error { get => _error; private set { _error = value; OnPropertyChanged(); } }
    public bool IsBusy { get => _isBusy; private set { _isBusy = value; OnPropertyChanged(); } }
    public bool ShouldFocusBarcode { get => _shouldFocusBarcode; private set { _shouldFocusBarcode = value; OnPropertyChanged(); } }

    private async Task StartDraftAsync() => await RunAsync(async () => Apply(await _client.CreateDraftAsync(CancellationToken.None)));

    private async Task ScanAsync()
    {
        var code = _barcodeInput.Normalize(Barcode ?? string.Empty);
        if (string.IsNullOrEmpty(code) || Draft is null)
        {
            return;
        }

        await RunAsync(async () =>
        {
            Apply(await _client.ScanAsync(Draft.Id, code, CancellationToken.None));
            Barcode = string.Empty;
            ShouldFocusBarcode = true;
            OnPropertyChanged(nameof(Barcode));
        });
    }

    private async Task IncrementAsync()
    {
        if (Draft is not null && SelectedLine is not null)
        {
            await RunAsync(async () => Apply(await _client.UpdateLineAsync(Draft.Id, SelectedLine.Id, SelectedLine.Quantity + 1m, CancellationToken.None)));
        }
    }

    private async Task DecrementAsync()
    {
        if (Draft is null || SelectedLine is null)
        {
            return;
        }

        if (SelectedLine.Quantity <= 1m)
        {
            await RemoveLineAsync();
            return;
        }

        await RunAsync(async () => Apply(await _client.UpdateLineAsync(Draft.Id, SelectedLine.Id, SelectedLine.Quantity - 1m, CancellationToken.None)));
    }

    private async Task RemoveLineAsync()
    {
        if (Draft is not null && SelectedLine is not null)
        {
            await RunAsync(async () => Apply(await _client.RemoveLineAsync(Draft.Id, SelectedLine.Id, CancellationToken.None)));
        }
    }

    private async Task ClearAllAsync()
    {
        if (Draft is not null)
        {
            await RunAsync(async () => Apply(await _client.ClearLinesAsync(Draft.Id, CancellationToken.None)));
        }
    }

    private async Task CancelAsync()
    {
        if (Draft is not null)
        {
            await RunAsync(async () => Apply(await _client.CancelAsync(Draft.Id, CancellationToken.None)));
        }
    }

    private async Task ConfirmAsync()
    {
        if (Draft is not null)
        {
            await RunAsync(async () => Apply(await _client.ConfirmAsync(Draft.Id, CancellationToken.None)));
        }
    }

    private void Apply(StockIntakeDto dto)
    {
        Draft = dto;
        Lines.Clear();
        foreach (var line in dto.Lines)
        {
            Lines.Add(line);
        }

        SelectedLine = null;
        Description = $"Taslak/fiş {dto.Id} durumu: {dto.Status}";
        OnPropertyChanged(nameof(Description));
    }

    private async Task RunAsync(Func<Task> operation)
    {
        IsBusy = true;
        Error = null;
        ShouldFocusBarcode = false;
        try
        {
            await operation();
        }
        catch (ApiClientException ex)
        {
            Error = ex.ErrorCode switch
            {
                "UnknownBarcode" => "Barkod bulunamadı.",
                "ConcurrencyConflict" => "Stok başka bir işlem tarafından güncellendi. Lütfen yenileyin.",
                _ => ex.Message
            };
        }
        catch (HttpRequestException)
        {
            Error = "Sunucuya ulaşılamadı.";
        }
        finally
        {
            IsBusy = false;
        }
    }
}

public sealed class ReportsViewModel() : PageViewModel("Raporlar", "Reporting remains outside Phase 2.");
public sealed class SettingsViewModel() : PageViewModel("Ayarlar", "Local server URL and deployment settings will be expanded in future phases.");
