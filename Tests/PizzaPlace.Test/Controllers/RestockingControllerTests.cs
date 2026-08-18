using Microsoft.AspNetCore.Mvc;
using PizzaPlace.Controllers;
using PizzaPlace.Models;
using PizzaPlace.Models.Types;
using PizzaPlace.Repositories;

using PizzaPlace.Services;

namespace PizzaPlace.Test.Controllers;

[TestClass]
public class RestockingControllerTests
{
    private static RestockingController GetController(
        Mock<IStockRepository> stockRepository,
        Mock<IAutoRestockService>? autoRestockService = null) =>
        new(stockRepository.Object, autoRestockService?.Object ?? new Mock<IAutoRestockService>().Object);

    [TestMethod]
    public async Task Restock_AddsAllItemsToStock_ReturnsOkWithUpdatedStock()
    {
        // Arrange
        var doughToAdd = new StockDto(StockType.Dough, 10);
        var cheeseToAdd = new StockDto(StockType.GratedCheese, 5);
        ComparableList<StockDto> inputStock = [doughToAdd, cheeseToAdd];

        var updatedDough = new StockDto(StockType.Dough, 25);
        var updatedCheese = new StockDto(StockType.GratedCheese, 15);

        var stockRepository = new Mock<IStockRepository>(MockBehavior.Strict);
        stockRepository.Setup(x => x.AddToStock(doughToAdd))
            .ReturnsAsync(updatedDough);
        stockRepository.Setup(x => x.AddToStock(cheeseToAdd))
            .ReturnsAsync(updatedCheese);

        var controller = GetController(stockRepository);

        // Act
        var result = await controller.Restock(inputStock);

        // Assert
        Assert.IsInstanceOfType<OkObjectResult>(result);
        var okResult = result as OkObjectResult;
        var returnedStocks = okResult?.Value as ComparableList<StockDto>;

        ComparableList<StockDto> expected = [updatedDough, updatedCheese];
        Assert.AreEqual(expected, returnedStocks);
        stockRepository.VerifyAll();
    }

    [TestMethod]
    public async Task AutoRestock_CallsService_ReturnsOkWithReport()
    {
        // Arrange
        var stockRepository = new Mock<IStockRepository>();
        var autoRestockService = new Mock<IAutoRestockService>(MockBehavior.Strict);
        var expectedReport = new AutoRestockReportDto([], 0, 0, 0, [], [], DateTimeOffset.UtcNow);

        autoRestockService.Setup(x => x.RunAutoRestockAsync())
            .ReturnsAsync(expectedReport);

        var controller = GetController(stockRepository, autoRestockService);

        // Act
        var result = await controller.AutoRestock();

        // Assert
        Assert.IsInstanceOfType<OkObjectResult>(result);
        var okResult = result as OkObjectResult;
        Assert.AreEqual(expectedReport, okResult?.Value);
        autoRestockService.VerifyAll();
    }
}
