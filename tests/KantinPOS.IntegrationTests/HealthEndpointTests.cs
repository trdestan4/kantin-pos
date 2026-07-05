using System.Net; using System.Net.Http.Json; using KantinPOS.Contracts.Health; using Microsoft.AspNetCore.Mvc.Testing;
namespace KantinPOS.IntegrationTests;
public sealed class HealthEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
 private readonly WebApplicationFactory<Program> _factory; public HealthEndpointTests(WebApplicationFactory<Program> factory)=>_factory=factory;
 [Fact] public async Task Health_endpoint_returns_real_response(){ var client=_factory.CreateClient(); var response=await client.GetAsync("/health"); Assert.Equal(HttpStatusCode.OK,response.StatusCode); var body=await response.Content.ReadFromJsonAsync<HealthResponse>(); Assert.NotNull(body); Assert.Equal("Healthy",body!.Status); Assert.True(body.ServerUtcTime > DateTimeOffset.MinValue); Assert.NotNull(body.Checks); Assert.True(body.Checks.ContainsKey("api")); }
}
