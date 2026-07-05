using KantinPOS.Contracts.Health;
using KantinPOS.Infrastructure;
using KantinPOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace KantinPOS.Server.Endpoints;

public static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health/live", () => Results.Ok(new HealthResponse(
            "Healthy",
            DateTimeOffset.UtcNow,
            new Dictionary<string, string> { ["api"] = "alive" })));

        app.MapGet("/health", CheckReadinessAsync);
        app.MapGet("/health/ready", CheckReadinessAsync);
        return app;
    }

    private static async Task<IResult> CheckReadinessAsync(
        IServiceProvider services,
        DatabaseConfigurationState databaseState,
        CancellationToken cancellationToken)
    {
        if (!databaseState.IsConfigured)
        {
            return Results.Json(
                new HealthResponse(
                    "NotReady",
                    DateTimeOffset.UtcNow,
                    new Dictionary<string, string>
                    {
                        ["api"] = "available",
                        ["database"] = "not-configured"
                    }),
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<KantinPosDbContext>();
        var canConnect = await db.Database.CanConnectAsync(cancellationToken);

        return canConnect
            ? Results.Ok(new HealthResponse(
                "Healthy",
                DateTimeOffset.UtcNow,
                new Dictionary<string, string> { ["api"] = "available", ["database"] = "reachable" }))
            : Results.Json(
                new HealthResponse(
                    "NotReady",
                    DateTimeOffset.UtcNow,
                    new Dictionary<string, string> { ["api"] = "available", ["database"] = "unreachable" }),
                statusCode: StatusCodes.Status503ServiceUnavailable);
    }
}
