using System.Net.WebSockets;
using System.Text;

namespace OrderService.Services;

public class OrderWebSocketHandler
{
    public async Task HandleAsync(WebSocket socket)
    {
        var welcomeMessage = Encoding.UTF8.GetBytes(
            "Connected to Order WebSocket Service."
        );

        await socket.SendAsync(
            welcomeMessage,
            WebSocketMessageType.Text,
            true,
            CancellationToken.None
        );

        var buffer = new byte[1024];

        while (socket.State == WebSocketState.Open)
        {
            var result = await socket.ReceiveAsync(
                new ArraySegment<byte>(buffer),
                CancellationToken.None
            );

            if (result.MessageType == WebSocketMessageType.Close)
            {
                await socket.CloseAsync(
                    WebSocketCloseStatus.NormalClosure,
                    "Connection closed",
                    CancellationToken.None
                );

                break;
            }

            var message = Encoding.UTF8.GetString(
                buffer, 0, result.Count
            );

            var response = Encoding.UTF8.GetBytes(
                "Order Service received: " + message
            );

            await socket.SendAsync(
                response,
                WebSocketMessageType.Text,
                true,
                CancellationToken.None
            );
        }
    }
}