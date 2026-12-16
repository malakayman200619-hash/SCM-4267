using Microsoft.AspNetCore.Mvc;
using InventoryService;
using Grpc.Core;

namespace OrderService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private static readonly List<Order> orders = new();

    private readonly Inventory.InventoryClient _inventoryClient;

    public OrdersController(Inventory.InventoryClient inventoryClient)
    {
        _inventoryClient = inventoryClient;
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

        int nextId = orders.Count + 1;
        string transactionId = "ORDER-" + nextId;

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

            order.Id = nextId;
            order.TransactionId = transactionId;
            order.Status = "Confirmed";

            orders.Add(order);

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