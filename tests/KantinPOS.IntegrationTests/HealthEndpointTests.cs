using System.Net;
using System.Net.Http.Json;
using KantinPOS.Contracts.Health;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace KantinPOS.IntegrationTests;

public sealed class HealthEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public HealthEndpointTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Fact]
    public async Task Live_endpoint_returns_real_response_without_database()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/health/live");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<HealthResponse>();
        Assert.NotNull(body);
        Assert.Equal("Healthy", body!.Status);
        Assert.True(body.Checks.ContainsKey("api"));
    }

    [Fact]
    public async Task Readiness_reports_not_ready_when_database_is_not_configured()
    {
        var factory = _factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:KantinPosDatabase"] = null });
        }));

        var client = factory.CreateClient();
        var response = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<HealthResponse>();
        Assert.NotNull(body);
        Assert.Equal("NotReady", body!.Status);
        Assert.Equal("not-configured", body.Checks["database"]);
    }
    [Fact]
    public async Task Readiness_reports_not_ready_when_database_is_configured_but_unreachable()
    {
        var factory = _factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:KantinPosDatabase"] = "Host=127.0.0.1;Port=1;Database=missing;Username=missing;Password=missing;Timeout=1"
            });
        }));

        var client = factory.CreateClient();
        var response = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<HealthResponse>();
        Assert.NotNull(body);
        Assert.Equal("NotReady", body!.Status);
        Assert.Equal("unreachable", body.Checks["database"]);
    }

}
