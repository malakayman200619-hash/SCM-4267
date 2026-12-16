

     using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using InventoryService;
using Grpc.Core;
using OrderService.Services;

namespace OrderService.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrdersController : ControllerBase
{
    private static readonly List<Order> orders = new();
    private static int nextId = 1;

    private readonly Inventory.InventoryClient _inventoryClient;
    private readonly OrderEventBroadcaster _broadcaster;

    public OrdersController(
        Inventory.InventoryClient inventoryClient,
        OrderEventBroadcaster broadcaster)
    {
        _inventoryClient = inventoryClient;
        _broadcaster = broadcaster;
    }

    [HttpGet]
    public IActionResult GetOrders()
    {
        return Ok(orders);
    }

    [HttpGet("{id}")]
    public IActionResult GetOrder(int id)
    {
        var order = orders.FirstOrDefault(o => o.Id == id);

        if (order == null)
            return NotFound("Order not found.");

        return Ok(order);
    }

    [HttpPost]
    public async Task<IActionResult> CreateOrder(Order order)
    {
        if (order.Quantity <= 0)
            return BadRequest("Quantity must be greater than zero.");

        if (string.IsNullOrWhiteSpace(order.CustomerName) ||
            string.IsNullOrWhiteSpace(order.ResourceId))
            return BadRequest("Customer name and Resource ID are required.");

        int id = nextId;
        string transactionId = "ORDER-" + id;

        try
        {
            var response = await _inventoryClient.ReserveAsync(
                new ReserveRequest
                {
                    TransactionId = transactionId,
                    ResourceId = order.ResourceId,
                    Quantity = order.Quantity
                });

            if (!response.Success)
                return BadRequest("Insufficient inventory or reservation failed.");

            order.Id = id;
            order.TransactionId = transactionId;
            order.Status = "Confirmed";

            orders.Add(order);
            nextId++;

            await NotifySubscribersAsync(order, "OrderCreated");

            return CreatedAtAction(
                nameof(GetOrder),
                new { id = order.Id },
                order);
        }
        catch (RpcException)
        {
            return StatusCode(503, "Inventory Service is unavailable.");
        }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateOrder(int id, Order updatedOrder)
    {
        var existingOrder = orders.FirstOrDefault(o => o.Id == id);

        if (existingOrder == null)
            return NotFound("Order not found.");

        if (string.IsNullOrWhiteSpace(updatedOrder.CustomerName))
            return BadRequest("Customer name is required.");

        if (updatedOrder.Quantity <= 0)
            return BadRequest("Quantity must be greater than zero.");

        try
        {
            var response = await _inventoryClient.AdjustAsync(
                new AdjustRequest
                {
                    TransactionId = existingOrder.TransactionId,
                    ResourceId = existingOrder.ResourceId,
                    NewQuantity = updatedOrder.Quantity
                });

            if (!response.Success)
                return BadRequest("Inventory adjustment failed.");

            existingOrder.CustomerName = updatedOrder.CustomerName;
            existingOrder.Quantity = updatedOrder.Quantity;

            await NotifySubscribersAsync(existingOrder, "OrderUpdated");

            return Ok(existingOrder);
        }
        catch (RpcException)
        {
            return StatusCode(503, "Inventory Service is unavailable.");
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteOrder(int id)
    {
        var existingOrder = orders.FirstOrDefault(o => o.Id == id);

        if (existingOrder == null)
            return NotFound("Order not found.");

        try
        {
            var response = await _inventoryClient.ReleaseAsync(
                new ReleaseRequest
                {
                    TransactionId = existingOrder.TransactionId
                });

            if (!response.Success)
                return Conflict("Inventory release failed.");

            existingOrder.Status = "Cancelled";

            await NotifySubscribersAsync(existingOrder, "OrderCancelled");

            orders.Remove(existingOrder);

            return Ok("Order cancelled and inventory released successfully.");
        }
        catch (RpcException)
        {
            return StatusCode(503, "Inventory Service is unavailable.");
        }
    }

    private async Task NotifySubscribersAsync(Order order, string eventType)
    {
        try
        {
            var availability = await _inventoryClient.GetAvailabilityAsync(
                new AvailabilityRequest
                {
                    ResourceId = order.ResourceId
                });

            await _broadcaster.BroadcastAsync(
                order.TransactionId,
                order.ResourceId,
                eventType,
                availability.AvailableCapacity);
        }
        catch (RpcException)
        {
            // Notification failure does not cancel a successful order operation.
        }
    }
}

public class Order
{
    public int Id { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public string ResourceId { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public string TransactionId { get; set; } = string.Empty;

    public string Status { get; set; } = "Pending";
}