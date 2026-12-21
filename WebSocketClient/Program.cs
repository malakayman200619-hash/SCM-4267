
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

Console.WriteLine("================================");
Console.WriteLine(" SCM-4267 WebSocket Client");
Console.WriteLine("================================");

Console.WriteLine("Getting Admin JWT Token...");

using var http = new HttpClient();

var loginResponse = await http.PostAsync(
    "http://localhost:5183/api/auth/login",
    new StringContent(
        """{"username":"admin","password":"Admin123"}""",
        Encoding.UTF8,
        "application/json"
    )
);

if (!loginResponse.IsSuccessStatusCode)
{
    Console.WriteLine("Login failed: " + loginResponse.StatusCode);
    return;
}

using var loginJson = JsonDocument.Parse(
    await loginResponse.Content.ReadAsStringAsync()
);

var token = loginJson.RootElement.GetProperty("token").GetString()!;

Console.WriteLine("JWT Token received successfully.");

var uri = new Uri(
    $"ws://localhost:5183/ws/orders?access_token={Uri.EscapeDataString(token)}"
);

using var socket = new ClientWebSocket();

try
{
    Console.WriteLine("Connecting...");

    await socket.ConnectAsync(uri, CancellationToken.None);

    Console.WriteLine("Connected successfully!");

    var message = """{"action":"subscribe","resourceId":"4267-R1"}""";
    var bytes = Encoding.UTF8.GetBytes(message);

    await socket.SendAsync(
        new ArraySegment<byte>(bytes),
        WebSocketMessageType.Text,
        true,
        CancellationToken.None
    );

    Console.WriteLine("Subscribed to 4267-R1");
    Console.WriteLine("Waiting for messages...");

    var buffer = new byte[4096];

    while (socket.State == WebSocketState.Open)
    {
        var result = await socket.ReceiveAsync(
            new ArraySegment<byte>(buffer),
            CancellationToken.None
        );

        if (result.MessageType == WebSocketMessageType.Close)
            break;

        Console.WriteLine(
            Encoding.UTF8.GetString(buffer, 0, result.Count)
        );
    }
}
catch (Exception ex)
{
    Console.WriteLine("Connection error: " + ex.Message);
}