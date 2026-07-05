using KantinPOS.Application;
using KantinPOS.Contracts.Health;
using KantinPOS.DeviceAdapters;
using KantinPOS.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseWindowsService();
builder.WebHost.UseUrls(builder.Configuration["KantinPOS:ServerUrl"] ?? "http://localhost:5000");
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler(_ => { });
builder.Services.AddKantinApplication().AddKantinInfrastructure().AddKantinDeviceAdapters();
var app = builder.Build();
app.UseExceptionHandler();
static HealthResponse Health() => new("Healthy", DateTimeOffset.UtcNow, new Dictionary<string, string> { ["api"] = "available", ["database"] = "not-configured-phase-1" });
app.MapGet("/health", () => Results.Ok(Health()));
app.MapGet("/health/live", () => Results.Ok(Health()));
app.Run();
public partial class Program { }
