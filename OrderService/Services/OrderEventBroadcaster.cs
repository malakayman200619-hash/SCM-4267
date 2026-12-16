using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace OrderService.Services;

public class OrderEventBroadcaster
{
    private readonly ConcurrentDictionary<WebSocket, string?> subscribers = new();

    public void Subscribe(WebSocket socket, string? resourceId)
    {
        subscribers[socket] = resourceId;
    }

    public void Unsubscribe(WebSocket socket)
    {
        subscribers.TryRemove(socket, out _);
    }

    public async Task BroadcastAsync(
        string transactionId,
        string resourceId,
        string eventType,
        int remainingCapacity)
    {
        var eventData = new
        {
            transactionId,
            resourceId,
            eventType,
            remainingCapacity
        };

        var json = JsonSerializer.Serialize(eventData);
        var message = Encoding.UTF8.GetBytes(json);

        foreach (var subscriber in subscribers)
        {
            var socket = subscriber.Key;
            var subscribedResource = subscriber.Value;

            if (socket.State != WebSocketState.Open)
            {
                Unsubscribe(socket);
                continue;
            }

            if (subscribedResource != null &&
                subscribedResource != resourceId)
                continue;

            try
            {
                await socket.SendAsync(
                    message,
                    WebSocketMessageType.Text,
                    true,
                    CancellationToken.None
                );
            }
            catch
            {
                Unsubscribe(socket);
            }
        }
    }
}