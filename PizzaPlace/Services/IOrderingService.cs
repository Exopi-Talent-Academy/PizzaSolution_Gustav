using PizzaPlace.Models;
using PizzaPlace.Pizzas;

namespace PizzaPlace.Services;

public interface IOrderingService
{
    Task<OrderReceiptDto> PlaceOrderAsync(PizzaOrder order);
    OrderTrackingDto? GetOrderStatus(Guid orderId);
    IEnumerable<OrderTrackingDto> GetAllOrders();
    Task<IEnumerable<Pizza>> HandlePizzaOrder(PizzaOrder order);
}
