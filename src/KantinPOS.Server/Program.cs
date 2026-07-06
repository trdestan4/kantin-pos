using KantinPOS.Application;
using KantinPOS.DeviceAdapters;
using KantinPOS.Infrastructure;
using KantinPOS.Server.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseWindowsService();
builder.WebHost.UseUrls(builder.Configuration["KantinPOS:ServerUrl"] ?? "http://localhost:5000");

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler(_ => { });
builder.Services
    .AddKantinApplication()
    .AddKantinInfrastructure(builder.Configuration)
    .AddKantinDeviceAdapters();

var app = builder.Build();

app.UseExceptionHandler();
app.MapHealthEndpoints();
app.MapCategoryEndpoints();
app.MapProductEndpoints();
app.MapInventoryEndpoints();
app.MapStockIntakeEndpoints();

app.Run();

public partial class Program { }
