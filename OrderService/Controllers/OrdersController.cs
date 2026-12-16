using Microsoft.AspNetCore.Mvc;

namespace OrderService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private static readonly List<Order> orders = new();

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
    public IActionResult CreateOrder(Order order)
    {
        if (order.Quantity <= 0)
            return BadRequest("Quantity must be greater than zero.");

        order.Id = orders.Count + 1;
        order.Status = "Pending";

        orders.Add(order);

        return CreatedAtAction(nameof(GetOrder),
            new { id = order.Id }, order);
    }
}

public class Order
{
    public int Id { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public string ResourceId { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public string Status { get; set; } = "Pending";
}