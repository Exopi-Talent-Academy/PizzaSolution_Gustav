using PizzaPlace.Models;

namespace PizzaPlace.Repositories;

public interface IOrderRepository
{
    Task SaveOrderAsync(OrderTrackingDto order);
    Task UpdateOrderAsync(OrderTrackingDto order);
    Task<OrderTrackingDto?> GetOrderAsync(Guid orderId);
    Task<IEnumerable<OrderTrackingDto>> GetAllOrdersAsync();
    Task ClearOrdersAsync();
}
