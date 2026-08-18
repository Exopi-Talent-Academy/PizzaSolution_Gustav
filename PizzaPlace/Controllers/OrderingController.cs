using Microsoft.AspNetCore.Mvc;
using PizzaPlace.Models;
using PizzaPlace.Services;

namespace PizzaPlace.Controllers;

[Route("api/order")]
public class OrderingController(IOrderingService orderingService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> PlacePizzaOrder([FromBody] PizzaOrder pizzaOrder)
    {
        var receipt = await orderingService.PlaceOrderAsync(pizzaOrder);
        return AcceptedAtAction(nameof(GetOrderStatus), new { orderId = receipt.OrderId }, receipt);
    }

    [HttpGet("{orderId:guid}")]
    public IActionResult GetOrderStatus(Guid orderId)
    {
        var status = orderingService.GetOrderStatus(orderId);
        if (status is null)
            return NotFound(new { message = $"Order with ID {orderId} was not found." });

        return Ok(status);
    }

    [HttpGet]
    public IActionResult GetAllOrders()
    {
        var orders = orderingService.GetAllOrders();
        return Ok(orders);
    }

    [HttpPost("sync")]
    public async Task<IActionResult> PlacePizzaOrderSync([FromBody] PizzaOrder pizzaOrder)
    {
        var pizzas = await orderingService.HandlePizzaOrder(pizzaOrder);
        return Ok(new { pizzas });
    }
}
