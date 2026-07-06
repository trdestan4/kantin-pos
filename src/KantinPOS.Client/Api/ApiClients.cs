using System.Net;
using System.Net.Http.Json;
using KantinPOS.Contracts.Catalog;
using KantinPOS.Contracts.Common;
using KantinPOS.Contracts.Inventory;

namespace KantinPOS.Client.Api;

public sealed class ApiClientException(HttpStatusCode statusCode, string errorCode, string message) : Exception(message)
{
    public HttpStatusCode StatusCode { get; } = statusCode;
    public string ErrorCode { get; } = errorCode;
}

public interface ICategoryApiClient
{
    Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken);
    Task<CategoryDto> CreateCategoryAsync(CreateCategoryRequest request, CancellationToken cancellationToken);
    Task<CategoryDto> UpdateCategoryAsync(Guid id, UpdateCategoryRequest request, CancellationToken cancellationToken);
}

public interface IProductApiClient
{
    Task<PagedResult<ProductSummaryDto>?> GetProductsAsync(string? search, bool? active, Guid? categoryId, CancellationToken cancellationToken);
    Task<ProductDto> GetProductAsync(Guid id, CancellationToken cancellationToken);
    Task<ProductDto> CreateProductAsync(CreateProductRequest request, CancellationToken cancellationToken);
    Task<ProductDto> UpdateProductAsync(Guid id, UpdateProductRequest request, CancellationToken cancellationToken);
    Task<ProductBarcodeDto> AddBarcodeAsync(Guid productId, AddBarcodeRequest request, CancellationToken cancellationToken);
    Task<ProductDto> MakeBarcodePrimaryAsync(Guid productId, Guid barcodeId, CancellationToken cancellationToken);
    Task<ProductDto> DeleteBarcodeAsync(Guid productId, Guid barcodeId, CancellationToken cancellationToken);
}

public interface IInventoryApiClient
{
    Task<PagedResult<InventoryItemDto>?> GetInventoryAsync(string? search, CancellationToken cancellationToken);
}

public interface IStockIntakeApiClient
{
    Task<StockIntakeDto> CreateDraftAsync(CancellationToken cancellationToken);
    Task<StockIntakeDto> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<StockIntakeDto> ScanAsync(Guid id, string barcode, CancellationToken cancellationToken);
    Task<StockIntakeDto> AddLineAsync(Guid id, Guid productId, decimal quantity, CancellationToken cancellationToken);
    Task<StockIntakeDto> UpdateLineAsync(Guid id, Guid lineId, decimal quantity, CancellationToken cancellationToken);
    Task<StockIntakeDto> RemoveLineAsync(Guid id, Guid lineId, CancellationToken cancellationToken);
    Task<StockIntakeDto> ClearLinesAsync(Guid id, CancellationToken cancellationToken);
    Task<StockIntakeDto> CancelAsync(Guid id, CancellationToken cancellationToken);
    Task<StockIntakeDto> ConfirmAsync(Guid id, CancellationToken cancellationToken);
}

internal static class ApiClientResponse
{
    public static async Task<T> ReadRequiredAsync<T>(this HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return await response.Content.ReadFromJsonAsync<T>(cancellationToken) ?? throw new ApiClientException(response.StatusCode, "EmptyResponse", "Sunucu boş yanıt döndürdü.");
        }

        var error = await response.Content.ReadFromJsonAsync<ApiError>(cancellationToken) ?? new ApiError("HttpError", response.ReasonPhrase ?? "Sunucu hatası.");
        throw new ApiClientException(response.StatusCode, error.Code, error.Message);
    }
}

public sealed class CategoryApiClient(HttpClient httpClient) : ICategoryApiClient
{
    public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken)
        => await httpClient.GetFromJsonAsync<List<CategoryDto>>("/api/categories", cancellationToken) ?? [];

    public async Task<CategoryDto> CreateCategoryAsync(CreateCategoryRequest request, CancellationToken cancellationToken)
        => await (await httpClient.PostAsJsonAsync("/api/categories", request, cancellationToken)).ReadRequiredAsync<CategoryDto>(cancellationToken);

    public async Task<CategoryDto> UpdateCategoryAsync(Guid id, UpdateCategoryRequest request, CancellationToken cancellationToken)
        => await (await httpClient.PutAsJsonAsync($"/api/categories/{id}", request, cancellationToken)).ReadRequiredAsync<CategoryDto>(cancellationToken);
}

public sealed class ProductApiClient(HttpClient httpClient) : IProductApiClient
{
    public Task<PagedResult<ProductSummaryDto>?> GetProductsAsync(string? search, bool? active, Guid? categoryId, CancellationToken cancellationToken)
        => httpClient.GetFromJsonAsync<PagedResult<ProductSummaryDto>>(
            $"/api/products?search={Uri.EscapeDataString(search ?? string.Empty)}&active={active?.ToString() ?? string.Empty}&categoryId={categoryId?.ToString() ?? string.Empty}&page=1&pageSize=25",
            cancellationToken);

    public async Task<ProductDto> GetProductAsync(Guid id, CancellationToken cancellationToken)
        => await (await httpClient.GetAsync($"/api/products/{id}", cancellationToken)).ReadRequiredAsync<ProductDto>(cancellationToken);

    public async Task<ProductDto> CreateProductAsync(CreateProductRequest request, CancellationToken cancellationToken)
        => await (await httpClient.PostAsJsonAsync("/api/products", request, cancellationToken)).ReadRequiredAsync<ProductDto>(cancellationToken);

    public async Task<ProductDto> UpdateProductAsync(Guid id, UpdateProductRequest request, CancellationToken cancellationToken)
        => await (await httpClient.PutAsJsonAsync($"/api/products/{id}", request, cancellationToken)).ReadRequiredAsync<ProductDto>(cancellationToken);

    public async Task<ProductBarcodeDto> AddBarcodeAsync(Guid productId, AddBarcodeRequest request, CancellationToken cancellationToken)
        => await (await httpClient.PostAsJsonAsync($"/api/products/{productId}/barcodes", request, cancellationToken)).ReadRequiredAsync<ProductBarcodeDto>(cancellationToken);

    public async Task<ProductDto> MakeBarcodePrimaryAsync(Guid productId, Guid barcodeId, CancellationToken cancellationToken)
        => await (await httpClient.PutAsync($"/api/products/{productId}/barcodes/{barcodeId}/primary", null, cancellationToken)).ReadRequiredAsync<ProductDto>(cancellationToken);

    public async Task<ProductDto> DeleteBarcodeAsync(Guid productId, Guid barcodeId, CancellationToken cancellationToken)
        => await (await httpClient.DeleteAsync($"/api/products/{productId}/barcodes/{barcodeId}", cancellationToken)).ReadRequiredAsync<ProductDto>(cancellationToken);
}

public sealed class InventoryApiClient(HttpClient httpClient) : IInventoryApiClient
{
    public Task<PagedResult<InventoryItemDto>?> GetInventoryAsync(string? search, CancellationToken cancellationToken)
        => httpClient.GetFromJsonAsync<PagedResult<InventoryItemDto>>($"/api/inventory?search={Uri.EscapeDataString(search ?? string.Empty)}&page=1&pageSize=25", cancellationToken);
}

public sealed class StockIntakeApiClient(HttpClient httpClient) : IStockIntakeApiClient
{
    public async Task<StockIntakeDto> CreateDraftAsync(CancellationToken cancellationToken)
        => await (await httpClient.PostAsJsonAsync("/api/stock-intakes", new CreateStockIntakeRequest(null, null), cancellationToken)).ReadRequiredAsync<StockIntakeDto>(cancellationToken);

    public async Task<StockIntakeDto> GetAsync(Guid id, CancellationToken cancellationToken)
        => await (await httpClient.GetAsync($"/api/stock-intakes/{id}", cancellationToken)).ReadRequiredAsync<StockIntakeDto>(cancellationToken);

    public async Task<StockIntakeDto> ScanAsync(Guid id, string barcode, CancellationToken cancellationToken)
        => await (await httpClient.PostAsJsonAsync($"/api/stock-intakes/{id}/scan", new ScanBarcodeRequest(barcode), cancellationToken)).ReadRequiredAsync<StockIntakeDto>(cancellationToken);

    public async Task<StockIntakeDto> AddLineAsync(Guid id, Guid productId, decimal quantity, CancellationToken cancellationToken)
        => await (await httpClient.PostAsJsonAsync($"/api/stock-intakes/{id}/lines", new UpsertStockIntakeLineRequest(productId, quantity), cancellationToken)).ReadRequiredAsync<StockIntakeDto>(cancellationToken);

    public async Task<StockIntakeDto> UpdateLineAsync(Guid id, Guid lineId, decimal quantity, CancellationToken cancellationToken)
        => await (await httpClient.PutAsJsonAsync($"/api/stock-intakes/{id}/lines/{lineId}", new UpdateStockIntakeLineRequest(quantity), cancellationToken)).ReadRequiredAsync<StockIntakeDto>(cancellationToken);

    public async Task<StockIntakeDto> RemoveLineAsync(Guid id, Guid lineId, CancellationToken cancellationToken)
        => await (await httpClient.DeleteAsync($"/api/stock-intakes/{id}/lines/{lineId}", cancellationToken)).ReadRequiredAsync<StockIntakeDto>(cancellationToken);

    public async Task<StockIntakeDto> ClearLinesAsync(Guid id, CancellationToken cancellationToken)
        => await (await httpClient.DeleteAsync($"/api/stock-intakes/{id}/lines", cancellationToken)).ReadRequiredAsync<StockIntakeDto>(cancellationToken);

    public async Task<StockIntakeDto> CancelAsync(Guid id, CancellationToken cancellationToken)
        => await (await httpClient.PostAsync($"/api/stock-intakes/{id}/cancel", null, cancellationToken)).ReadRequiredAsync<StockIntakeDto>(cancellationToken);

    public async Task<StockIntakeDto> ConfirmAsync(Guid id, CancellationToken cancellationToken)
        => await (await httpClient.PostAsync($"/api/stock-intakes/{id}/confirm", null, cancellationToken)).ReadRequiredAsync<StockIntakeDto>(cancellationToken);
}
