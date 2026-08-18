using PizzaPlace.Models;
using PizzaPlace.Repositories;
using PizzaPlace.Services;

namespace PizzaPlace.Test.Services;

[TestClass]
public class AnalyticsServiceTests
{
    [TestMethod]
    public async Task GetAnalyticsReportAsync_AggregatesSalesAndInventoryCorrectly()
    {
        // Arrange
        var stockRepo = new FakeStockRepository();
        var orderingServiceMock = new Mock<IOrderingService>();
        var orderId = Guid.NewGuid();
        var tracking = new OrderTrackingDto(orderId, "Ready", 35.50, 10, "NormalPizzaOven", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, []);

        orderingServiceMock.Setup(x => x.GetAllOrders()).Returns([tracking]);

        var analyticsService = new AnalyticsService(orderingServiceMock.Object, stockRepo);

        // Act
        var report = await analyticsService.GetAnalyticsReportAsync();

        // Assert
        Assert.IsNotNull(report);
        Assert.AreEqual(1, report.TotalOrdersPlaced);
        Assert.AreEqual(35.50, report.TotalRevenue);
        Assert.IsTrue(report.TopPizzas.Count > 0);
        Assert.IsTrue(report.TopDrinks.Count > 0);
        Assert.IsTrue(report.TopSides.Count > 0);
        Assert.IsTrue(report.CurrentStockLevels.Count > 0);
    }
}
