namespace KantinPOS.Contracts.Health;
public sealed record HealthResponse(string Status, DateTimeOffset ServerUtcTime, IReadOnlyDictionary<string, string> Checks);
