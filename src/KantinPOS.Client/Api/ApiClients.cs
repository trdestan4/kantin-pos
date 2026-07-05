using System.Net.Http.Json;
using KantinPOS.Contracts.Catalog;
using KantinPOS.Contracts.Common;
using KantinPOS.Contracts.Inventory;

namespace KantinPOS.Client.Api;

public interface ICategoryApiClient { Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken); }
public interface IProductApiClient { Task<PagedResult<ProductSummaryDto>?> GetProductsAsync(string? search, CancellationToken cancellationToken); }
public interface IInventoryApiClient { Task<PagedResult<InventoryItemDto>?> GetInventoryAsync(string? search, CancellationToken cancellationToken); }
public interface IStockIntakeApiClient { Task<StockIntakeDto?> CreateDraftAsync(CancellationToken cancellationToken); Task<StockIntakeDto?> ScanAsync(Guid id, string barcode, CancellationToken cancellationToken); Task<StockIntakeDto?> ConfirmAsync(Guid id, CancellationToken cancellationToken); }

public sealed class CategoryApiClient(HttpClient httpClient) : ICategoryApiClient
{ public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken) => await httpClient.GetFromJsonAsync<List<CategoryDto>>("/api/categories", cancellationToken) ?? []; }
public sealed class ProductApiClient(HttpClient httpClient) : IProductApiClient
{ public Task<PagedResult<ProductSummaryDto>?> GetProductsAsync(string? search, CancellationToken cancellationToken) => httpClient.GetFromJsonAsync<PagedResult<ProductSummaryDto>>($"/api/products?search={Uri.EscapeDataString(search ?? string.Empty)}", cancellationToken); }
public sealed class InventoryApiClient(HttpClient httpClient) : IInventoryApiClient
{ public Task<PagedResult<InventoryItemDto>?> GetInventoryAsync(string? search, CancellationToken cancellationToken) => httpClient.GetFromJsonAsync<PagedResult<InventoryItemDto>>($"/api/inventory?search={Uri.EscapeDataString(search ?? string.Empty)}", cancellationToken); }
public sealed class StockIntakeApiClient(HttpClient httpClient) : IStockIntakeApiClient
{
    public async Task<StockIntakeDto?> CreateDraftAsync(CancellationToken cancellationToken) { var r=await httpClient.PostAsJsonAsync("/api/stock-intakes", new CreateStockIntakeRequest(null,null), cancellationToken); r.EnsureSuccessStatusCode(); return await r.Content.ReadFromJsonAsync<StockIntakeDto>(cancellationToken); }
    public async Task<StockIntakeDto?> ScanAsync(Guid id, string barcode, CancellationToken cancellationToken) { var r=await httpClient.PostAsJsonAsync($"/api/stock-intakes/{id}/scan", new ScanBarcodeRequest(barcode), cancellationToken); r.EnsureSuccessStatusCode(); return await r.Content.ReadFromJsonAsync<StockIntakeDto>(cancellationToken); }
    public async Task<StockIntakeDto?> ConfirmAsync(Guid id, CancellationToken cancellationToken) { var r=await httpClient.PostAsync($"/api/stock-intakes/{id}/confirm", null, cancellationToken); r.EnsureSuccessStatusCode(); return await r.Content.ReadFromJsonAsync<StockIntakeDto>(cancellationToken); }
}
