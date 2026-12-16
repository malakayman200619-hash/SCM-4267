using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using OrderService.Services;
using OrderService.Security;
using SoapCore;
using Grpc.Net.Client;
using InventoryService;

var builder = WebApplication.CreateBuilder(args);

// JWT Configuration
var jwtSecret = Environment.GetEnvironmentVariable("JWT_SECRET");

if (string.IsNullOrWhiteSpace(jwtSecret))
{
    throw new InvalidOperationException("JWT_SECRET is missing.");
}

var jwtKey = Convert.FromBase64String(jwtSecret);

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = "SCM-4267",
            ValidateAudience = true,
            ValidAudience = "SCM-4267-API",
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(jwtKey),
            ClockSkew = TimeSpan.Zero
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var token = context.Request.Query["access_token"];

                if (!string.IsNullOrEmpty(token) &&
                    context.HttpContext.Request.Path == "/ws/orders")
                {
                    context.Token = token;
                }

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddSingleton<JwtTokenService>();

builder.Services.AddControllers();
builder.Services.AddSingleton<OrderEventBroadcaster>();
builder.Services.AddSoapCore();
builder.Services.AddSingleton<IOrderSoapService, OrderSoapService>();
builder.Services.AddOpenApi();

// Connect to Inventory gRPC Service
AppContext.SetSwitch(
    "System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport",
    true
);

builder.Services.AddSingleton(_ =>
{
    var inventoryAddress =
        Environment.GetEnvironmentVariable("INVENTORY_GRPC_ADDRESS")
        ?? "http://localhost:5255";

    var channel = GrpcChannel.ForAddress(inventoryAddress);
    return new Inventory.InventoryClient(channel);
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseWebSockets();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Protected WebSocket Endpoint
app.Map("/ws/orders", async context =>
{
    var authResult = await context.AuthenticateAsync(
        JwtBearerDefaults.AuthenticationScheme
    );

    if (!authResult.Succeeded)
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return;
    }

    context.User = authResult.Principal!;

    if (context.WebSockets.IsWebSocketRequest)
    {
        var broadcaster = context.RequestServices
            .GetRequiredService<OrderEventBroadcaster>();

        var handler = new OrderWebSocketHandler(broadcaster);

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