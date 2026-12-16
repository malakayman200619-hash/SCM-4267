
using Microsoft.AspNetCore.Routing;
using OrderService.Services;
using SoapCore;
using Grpc.Net.Client;
using InventoryService;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Connect to Inventory gRPC Service
AppContext.SetSwitch(
    "System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport",
    true
);

builder.Services.AddSingleton(_ =>
{
    var channel = GrpcChannel.ForAddress("http://localhost:5255");
    return new Inventory.InventoryClient(channel);
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseWebSockets();
app.UseAuthorization();

app.MapControllers();

// WebSocket Endpoint
app.Map("/ws/orders", async context =>
{
    if (context.WebSockets.IsWebSocketRequest)
    {
        var handler = new OrderWebSocketHandler();

        using var socket = await context.WebSockets.AcceptWebSocketAsync();

        await handler.HandleAsync(socket);
    }
    else
    {
        context.Response.StatusCode = 400;
        await context.Response.WriteAsync("WebSocket connection required.");
    }
});

// SOAP Endpoint
((IEndpointRouteBuilder)app).UseSoapEndpoint<IOrderSoapService>(
    "/OrderService.asmx",
    new SoapEncoderOptions(),
    SoapSerializer.XmlSerializer
);

app.Run();