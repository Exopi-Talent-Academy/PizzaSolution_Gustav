using PizzaPlace.Models;
using PizzaPlace.Models.Types;
using PizzaPlace.Repositories;
using PizzaPlace.Services;

namespace PizzaPlace.Test.Services;

[TestClass]
public class AutoRestockServiceTests
{
    [TestMethod]
    public async Task RunAutoRestockAsync_EnforcesSpoilageLimitsAndCalculatesConsolidatedSavings()
    {
        // Arrange
        var stockRepo = new FakeStockRepository();
        var orderingServiceMock = new Mock<IOrderingService>();
        orderingServiceMock.Setup(x => x.GetAllOrders()).Returns([]);

        var autoRestockService = new AutoRestockService(stockRepo, orderingServiceMock.Object);

        // Act
        var report = await autoRestockService.RunAutoRestockAsync();

        // Assert
        Assert.IsNotNull(report);
        Assert.IsTrue(report.TotalUnitsRestocked > 0);
        Assert.IsTrue(report.ConsolidatedItemsCount > 0);
        Assert.IsTrue(report.EstimatedDeliverySavings >= 0);

        // Verify perishable items do not exceed 100 units (spoilage prevention)
        var doughStock = await stockRepo.GetStock(StockType.Dough);
        var tomatoStock = await stockRepo.GetStock(StockType.Tomatoes);

        Assert.IsTrue(doughStock.Amount <= 100, "Dough stock should be capped at 100 to prevent spoilage.");
        Assert.IsTrue(tomatoStock.Amount <= 100, "Tomato stock should be capped at 100 to prevent spoilage.");
    }
}
