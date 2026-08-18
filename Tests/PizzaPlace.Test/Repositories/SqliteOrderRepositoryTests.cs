using PizzaPlace.Models;
using PizzaPlace.Pizzas;
using PizzaPlace.Repositories;

namespace PizzaPlace.Test.Repositories;

[TestClass]
public class SqliteOrderRepositoryTests
{
    private string _dbPath = string.Empty;
    private OrderRepository _repository = null!;

    [TestInitialize]
    public void Setup()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"test_order_{Guid.NewGuid():N}.db");
        _repository = new OrderRepository($"Data Source={_dbPath}");
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (File.Exists(_dbPath))
        {
            try { File.Delete(_dbPath); } catch { /* Ignore */ }
        }
    }

    [TestMethod]
    public async Task SaveOrder_AndGetOrder_PersistsCorrectly()
    {
        // Arrange
        var orderId = Guid.NewGuid();
        var order = new OrderTrackingDto(
            OrderId: orderId,
            Status: "Preparing",
            TotalCost: 45.50,
            EstimatedTimeMinutes: 10,
            ChosenOven: "GiantRevolvingPizzaOven",
            PlacedAt: DateTimeOffset.UtcNow,
            CompletedAt: null,
            PreparedPizzas: null
        );

        // Act
        await _repository.SaveOrderAsync(order);
        var retrieved = await _repository.GetOrderAsync(orderId);

        // Assert
        Assert.IsNotNull(retrieved);
        Assert.AreEqual(order.OrderId, retrieved.OrderId);
        Assert.AreEqual(order.Status, retrieved.Status);
        Assert.AreEqual(order.TotalCost, retrieved.TotalCost);
        Assert.AreEqual(order.ChosenOven, retrieved.ChosenOven);
    }

    [TestMethod]
    public async Task UpdateOrder_UpdatesStatusAndCompletedTime()
    {
        // Arrange
        var orderId = Guid.NewGuid();
        var placedAt = DateTimeOffset.UtcNow;
        var order = new OrderTrackingDto(
            OrderId: orderId,
            Status: "Preparing",
            TotalCost: 20.00,
            EstimatedTimeMinutes: 10,
            ChosenOven: "NormalPizzaOven",
            PlacedAt: placedAt,
            CompletedAt: null,
            PreparedPizzas: null
        );
        await _repository.SaveOrderAsync(order);

        var completedAt = DateTimeOffset.UtcNow;
        var updatedOrder = order with
        {
            Status = "Ready",
            CompletedAt = completedAt,
            PreparedPizzas = [new StandardPizza()]
        };

        // Act
        await _repository.UpdateOrderAsync(updatedOrder);
        var retrieved = await _repository.GetOrderAsync(orderId);

        // Assert
        Assert.IsNotNull(retrieved);
        Assert.AreEqual("Ready", retrieved.Status);
        Assert.IsNotNull(retrieved.CompletedAt);
        Assert.IsNotNull(retrieved.PreparedPizzas);
        Assert.AreEqual(1, retrieved.PreparedPizzas.Count);
    }

    [TestMethod]
    public async Task ClearOrders_RemovesAllOrdersFromDatabase()
    {
        // Arrange
        var order1 = new OrderTrackingDto(Guid.NewGuid(), "Preparing", 10.0, 10, "NormalPizzaOven", DateTimeOffset.UtcNow, null, null);
        var order2 = new OrderTrackingDto(Guid.NewGuid(), "Ready", 20.0, 10, "NormalPizzaOven", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, null);
        await _repository.SaveOrderAsync(order1);
        await _repository.SaveOrderAsync(order2);

        var beforeClear = await _repository.GetAllOrdersAsync();
        Assert.AreEqual(2, beforeClear.Count());

        // Act
        await _repository.ClearOrdersAsync();
        var afterClear = await _repository.GetAllOrdersAsync();

        // Assert
        Assert.AreEqual(0, afterClear.Count());
    }
}
