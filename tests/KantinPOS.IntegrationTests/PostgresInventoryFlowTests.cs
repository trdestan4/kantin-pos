using System.Net;
using System.Net.Http.Json;
using KantinPOS.Contracts.Catalog;
using KantinPOS.Contracts.Common;
using KantinPOS.Contracts.Inventory;
using KantinPOS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace KantinPOS.IntegrationTests;

[Collection("PostgresIntegration")]
public sealed class PostgresInventoryFlowTests
{
    private static bool Enabled => string.Equals(Environment.GetEnvironmentVariable("KANTINPOS_RUN_POSTGRES_TESTS"), "true", StringComparison.OrdinalIgnoreCase);
    private static string ConnectionString => Environment.GetEnvironmentVariable("ConnectionStrings__KantinPosDatabase") ?? string.Empty;

    [Fact]
    public async Task Full_inventory_flow_uses_real_postgresql_when_enabled()
    {
        if (!Enabled)
        {
            return;
        }

        await using var factory = CreateFactory();
        await ResetDatabaseAsync(factory.Services);
        var client = factory.CreateClient();

        var live = await client.GetAsync("/health/live");
        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
        var ready = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);

        var categoryResponse = await client.PostAsJsonAsync("/api/categories", new CreateCategoryRequest("İçecek", null));
        Assert.Equal(HttpStatusCode.Created, categoryResponse.StatusCode);
        var category = await categoryResponse.Content.ReadFromJsonAsync<CategoryDto>();
        Assert.NotNull(category);

        var invalidProduct = await client.PostAsJsonAsync("/api/products", new CreateProductRequest(Guid.NewGuid(), null, "Kola", null, 1m, 2m, "TRY", 10m, false));
        Assert.Equal(HttpStatusCode.NotFound, invalidProduct.StatusCode);

        var productResponse = await client.PostAsJsonAsync("/api/products", new CreateProductRequest(category!.Id, "SKU-1", "Kola", null, 1m, 2m, "TRY", 10m, false));
        Assert.Equal(HttpStatusCode.Created, productResponse.StatusCode);
        var product = await productResponse.Content.ReadFromJsonAsync<ProductDto>();
        Assert.NotNull(product);

        var barcodeResponse = await client.PostAsJsonAsync($"/api/products/{product!.Id}/barcodes", new AddBarcodeRequest("001234", true));
        Assert.Equal(HttpStatusCode.Created, barcodeResponse.StatusCode);
        var duplicateBarcode = await client.PostAsJsonAsync($"/api/products/{product.Id}/barcodes", new AddBarcodeRequest("001234", false));
        Assert.Equal(HttpStatusCode.Conflict, duplicateBarcode.StatusCode);

        var lookup = await client.GetAsync("/api/products/by-barcode/001234");
        Assert.Equal(HttpStatusCode.OK, lookup.StatusCode);
        var unknown = await client.GetAsync("/api/products/by-barcode/009999");
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);

        var draftResponse = await client.PostAsJsonAsync("/api/stock-intakes", new CreateStockIntakeRequest(null, null));
        Assert.Equal(HttpStatusCode.Created, draftResponse.StatusCode);
        var draft = await draftResponse.Content.ReadFromJsonAsync<StockIntakeDto>();
        Assert.NotNull(draft);

        var firstScan = await client.PostAsJsonAsync($"/api/stock-intakes/{draft!.Id}/scan", new ScanBarcodeRequest("001234"));
        Assert.Equal(HttpStatusCode.OK, firstScan.StatusCode);
        var afterFirstScan = await firstScan.Content.ReadFromJsonAsync<StockIntakeDto>();
        Assert.Equal(1m, afterFirstScan!.Lines.Single().Quantity);

        var secondScan = await client.PostAsJsonAsync($"/api/stock-intakes/{draft.Id}/scan", new ScanBarcodeRequest("001234"));
        var afterSecondScan = await secondScan.Content.ReadFromJsonAsync<StockIntakeDto>();
        Assert.Equal(2m, afterSecondScan!.Lines.Single().Quantity);

        var productList = await client.GetFromJsonAsync<PagedResult<ProductSummaryDto>>("/api/products");
        Assert.Equal("001234", productList!.Items.Single().PrimaryBarcode);

        var inventoryBefore = await (await client.GetFromJsonAsync<PagedResult<InventoryItemDto>>("/api/inventory"))!.Items.SingleAsyncForTest();
        Assert.Equal(0m, inventoryBefore.Quantity);

        var confirm = await client.PostAsync($"/api/stock-intakes/{draft.Id}/confirm", null);
        Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);
        var duplicateConfirm = await client.PostAsync($"/api/stock-intakes/{draft.Id}/confirm", null);
        Assert.Equal(HttpStatusCode.Conflict, duplicateConfirm.StatusCode);

        var inventoryAfter = await (await client.GetFromJsonAsync<PagedResult<InventoryItemDto>>("/api/inventory"))!.Items.SingleAsyncForTest();
        Assert.Equal(2m, inventoryAfter.Quantity);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<KantinPosDbContext>();
        Assert.Single(await db.StockMovements.ToListAsync());
        Assert.Contains(await db.AuditLogs.Select(x => x.Action).ToListAsync(), x => x == "StockIntakeConfirmed");
    }


    [Fact]
    public async Task Concurrent_scans_increment_same_line_twice_when_enabled()
    {
        if (!Enabled)
        {
            return;
        }

        await using var factory = CreateFactory();
        await ResetDatabaseAsync(factory.Services);
        var client = factory.CreateClient();
        var (intakeId, _) = await SeedIntakeWithoutScanAsync(client);

        var scans = await Task.WhenAll(
            client.PostAsJsonAsync($"/api/stock-intakes/{intakeId}/scan", new ScanBarcodeRequest("0001")),
            client.PostAsJsonAsync($"/api/stock-intakes/{intakeId}/scan", new ScanBarcodeRequest("0001")));

        Assert.All(scans, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        var final = await client.GetFromJsonAsync<StockIntakeDto>($"/api/stock-intakes/{intakeId}");
        Assert.Equal(2m, final!.Lines.Single().Quantity);
    }

    [Fact]
    public async Task Missing_line_returns_404_when_enabled()
    {
        if (!Enabled)
        {
            return;
        }

        await using var factory = CreateFactory();
        await ResetDatabaseAsync(factory.Services);
        var client = factory.CreateClient();
        var (intakeId, _) = await SeedIntakeAsync(client);

        var update = await client.PutAsJsonAsync($"/api/stock-intakes/{intakeId}/lines/{Guid.NewGuid()}", new UpdateStockIntakeLineRequest(3m));
        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);

        var remove = await client.DeleteAsync($"/api/stock-intakes/{intakeId}/lines/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, remove.StatusCode);
    }

    [Fact]
    public async Task Failed_confirmation_rolls_back_all_stock_effects_when_enabled()
    {
        if (!Enabled)
        {
            return;
        }

        await using var factory = CreateFactory();
        await ResetDatabaseAsync(factory.Services);
        var client = factory.CreateClient();

        var category = await (await client.PostAsJsonAsync("/api/categories", new CreateCategoryRequest("Rollback", null))).Content.ReadFromJsonAsync<CategoryDto>();
        var productA = await (await client.PostAsJsonAsync("/api/products", new CreateProductRequest(category!.Id, "A", "A", null, 1m, 1m, "TRY", 0m, false))).Content.ReadFromJsonAsync<ProductDto>();
        var productB = await (await client.PostAsJsonAsync("/api/products", new CreateProductRequest(category.Id, "B", "B", null, 1m, 1m, "TRY", 0m, false))).Content.ReadFromJsonAsync<ProductDto>();
        var intake = await (await client.PostAsJsonAsync("/api/stock-intakes", new CreateStockIntakeRequest(null, null))).Content.ReadFromJsonAsync<StockIntakeDto>();
        await client.PostAsJsonAsync($"/api/stock-intakes/{intake!.Id}/lines", new UpsertStockIntakeLineRequest(productA!.Id, 1m));
        await client.PostAsJsonAsync($"/api/stock-intakes/{intake.Id}/lines", new UpsertStockIntakeLineRequest(productB!.Id, 1m));

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<KantinPosDbContext>();
            var product = await db.Products.SingleAsync(x => x.Id == productB.Id);
            product.Deactivate(DateTimeOffset.UtcNow);
            await db.SaveChangesAsync();
        }

        var confirm = await client.PostAsync($"/api/stock-intakes/{intake.Id}/confirm", null);
        Assert.Equal(HttpStatusCode.Conflict, confirm.StatusCode);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<KantinPosDbContext>();
            Assert.All(await db.InventoryLevels.ToListAsync(), level => Assert.Equal(0m, level.Quantity));
            Assert.Empty(await db.StockMovements.ToListAsync());
            Assert.DoesNotContain(await db.AuditLogs.Select(x => x.Action).ToListAsync(), action => action == "StockIntakeConfirmed");
        }
    }

    [Fact]
    public async Task Concurrent_confirmation_increments_inventory_once_when_enabled()
    {
        if (!Enabled)
        {
            return;
        }

        await using var factory = CreateFactory();
        await ResetDatabaseAsync(factory.Services);
        var client = factory.CreateClient();
        var (intakeId, productId) = await SeedIntakeAsync(client);

        var results = await Task.WhenAll(
            client.PostAsync($"/api/stock-intakes/{intakeId}/confirm", null),
            client.PostAsync($"/api/stock-intakes/{intakeId}/confirm", null));

        Assert.Contains(results, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Contains(results, response => response.StatusCode == HttpStatusCode.Conflict);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<KantinPosDbContext>();
        var level = await db.InventoryLevels.SingleAsync(x => x.ProductId == productId);
        Assert.Equal(1m, level.Quantity);
    }

    private static WebApplicationFactory<Program> CreateFactory()
        => new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:KantinPosDatabase"] = ConnectionString });
        }));

    private static async Task ResetDatabaseAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<KantinPosDbContext>();
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();
    }

    private static async Task<(Guid IntakeId, Guid ProductId)> SeedIntakeAsync(HttpClient client)
    {
        var seeded = await SeedIntakeWithoutScanAsync(client);
        await client.PostAsJsonAsync($"/api/stock-intakes/{seeded.IntakeId}/scan", new ScanBarcodeRequest("0001"));
        return seeded;
    }

    private static async Task<(Guid IntakeId, Guid ProductId)> SeedIntakeWithoutScanAsync(HttpClient client)
    {
        var category = await (await client.PostAsJsonAsync("/api/categories", new CreateCategoryRequest("Test", null))).Content.ReadFromJsonAsync<CategoryDto>();
        var product = await (await client.PostAsJsonAsync("/api/products", new CreateProductRequest(category!.Id, null, "Ürün", null, 1m, 1m, "TRY", 0m, false))).Content.ReadFromJsonAsync<ProductDto>();
        await client.PostAsJsonAsync($"/api/products/{product!.Id}/barcodes", new AddBarcodeRequest("0001", true));
        var intake = await (await client.PostAsJsonAsync("/api/stock-intakes", new CreateStockIntakeRequest(null, null))).Content.ReadFromJsonAsync<StockIntakeDto>();
        return (intake!.Id, product.Id);
    }
}

[CollectionDefinition("PostgresIntegration", DisableParallelization = true)]
public sealed class PostgresIntegrationCollection
{
}

internal static class TestCollectionExtensions
{
    public static Task<T> SingleAsyncForTest<T>(this IEnumerable<T> source) => Task.FromResult(source.Single());
}
