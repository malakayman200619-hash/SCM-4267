using InventoryService.Services;
using InventoryService.Data;

var builder = WebApplication.CreateBuilder(args);

// Add gRPC
builder.Services.AddGrpc();

// Register inventory classes
builder.Services.AddSingleton<InventoryStore>();
builder.Services.AddSingleton<InventoryManager>();

var app = builder.Build();
app.MapGrpcService<InventoryGrpcService>();
app.MapGet("/", () => "Inventory Service is running.");

app.Run();