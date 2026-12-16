
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace OrderService.Services;

public class OrderWebSocketHandler
{
    private readonly OrderEventBroadcaster _broadcaster;

    public OrderWebSocketHandler(OrderEventBroadcaster broadcaster)
    {
        _broadcaster = broadcaster;
    }

    public async Task HandleAsync(WebSocket socket)
    {
        var buffer = new byte[4096];

        try
        {
            while (socket.State == WebSocketState.Open)
            {
                var result = await socket.ReceiveAsync(
                    new ArraySegment<byte>(buffer),
                    CancellationToken.None
                );

                if (result.MessageType == WebSocketMessageType.Close)
                    break;

                if (result.MessageType != WebSocketMessageType.Text)
                {
                    await SendMessage(socket, new
                    {
                        type = "error",
                        message = "Only text JSON messages are supported."
                    });

                    continue;
                }

                var message = Encoding.UTF8.GetString(
                    buffer, 0, result.Count
                );

                try
                {
                    using var document = JsonDocument.Parse(message);
                    var root = document.RootElement;

                    if (!root.TryGetProperty("action", out var actionElement) ||
                        actionElement.GetString() != "subscribe")
                    {
                        await SendMessage(socket, new
                        {
                            type = "error",
                            message = "Invalid action. Use subscribe."
                        });

                        continue;
                    }

                    if (!root.TryGetProperty("resourceId", out var resourceElement) ||
                        string.IsNullOrWhiteSpace(resourceElement.GetString()))
                    {
                        await SendMessage(socket, new
                        {
                            type = "error",
                            message = "Resource ID is required."
                        });

                        continue;
                    }

                    string resourceId = resourceElement.GetString()!;

                    _broadcaster.Subscribe(socket, resourceId);

                    await SendMessage(socket, new
                    {
                        type = "acknowledgment",
                        message = "Subscription successful.",
                        resourceId = resourceId
                    });
                }
                catch (JsonException)
                {
                    await SendMessage(socket, new
                    {
                        type = "error",
                        message = "Invalid JSON format."
                    });
                }
            }
        }
        finally
        {
            _broadcaster.Unsubscribe(socket);

            if (socket.State == WebSocketState.Open ||
                socket.State == WebSocketState.CloseReceived)
            {
                await socket.CloseAsync(
                    WebSocketCloseStatus.NormalClosure,
                    "Connection closed",
                    CancellationToken.None
                );
            }
        }
    }

    private static async Task SendMessage(WebSocket socket, object data)
    {
        var json = JsonSerializer.Serialize(data);
        var bytes = Encoding.UTF8.GetBytes(json);

        await socket.SendAsync(
            bytes,
            WebSocketMessageType.Text,
            true,
            CancellationToken.None
        );
    }
}
