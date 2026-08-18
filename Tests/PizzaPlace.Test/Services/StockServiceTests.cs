using PizzaPlace.Models;
using PizzaPlace.Models.Types;
using PizzaPlace.Repositories;
using PizzaPlace.Services;

namespace PizzaPlace.Test.Services;

[TestClass]
public class StockServiceTests
{
    private static StockService GetService(Mock<IStockRepository> stockRepository) =>
        new(stockRepository.Object);

    [TestMethod]
    public async Task HasInsufficientStock_WhenStockIsSufficient_ReturnsFalse()
    {
        // Arrange
        var order = new PizzaOrder([
            new PizzaAmount(PizzaRecipeType.StandardPizza, 2),
        ]);
        var standardRecipe = new PizzaRecipeDto(PizzaRecipeType.StandardPizza, [
            new StockDto(StockType.Dough, 1),
            new StockDto(StockType.Tomatoes, 2),
        ], 10);
        ComparableList<PizzaRecipeDto> recipes = [standardRecipe];

        var stockRepository = new Mock<IStockRepository>(MockBehavior.Strict);
        stockRepository.Setup(x => x.GetStock(StockType.Dough))
            .ReturnsAsync(new StockDto(StockType.Dough, 10));
        stockRepository.Setup(x => x.GetStock(StockType.Tomatoes))
            .ReturnsAsync(new StockDto(StockType.Tomatoes, 10));

        var service = GetService(stockRepository);

        // Act
        var actual = await service.HasInsufficientStock(order, recipes);

        // Assert
        Assert.IsFalse(actual);
        stockRepository.VerifyAll();
    }

    [TestMethod]
    public async Task HasInsufficientStock_WhenStockIsInsufficient_ReturnsTrue()
    {
        // Arrange
        var order = new PizzaOrder([
            new PizzaAmount(PizzaRecipeType.StandardPizza, 5),
        ]);
        var standardRecipe = new PizzaRecipeDto(PizzaRecipeType.StandardPizza, [
            new StockDto(StockType.Dough, 2), // Needs 10
            new StockDto(StockType.Tomatoes, 1),
        ], 10);
        ComparableList<PizzaRecipeDto> recipes = [standardRecipe];

        var stockRepository = new Mock<IStockRepository>(MockBehavior.Strict);
        stockRepository.Setup(x => x.GetStock(StockType.Dough))
            .ReturnsAsync(new StockDto(StockType.Dough, 4)); // Only 4 available

        var service = GetService(stockRepository);

        // Act
        var actual = await service.HasInsufficientStock(order, recipes);

        // Assert
        Assert.IsTrue(actual);
        stockRepository.VerifyAll();
    }

    [TestMethod]
    public async Task GetStock_TakesAllRequiredIngredients_ReturnsTakenStockList()
    {
        // Arrange
        var order = new PizzaOrder([
            new PizzaAmount(PizzaRecipeType.StandardPizza, 2),
        ]);
        var standardRecipe = new PizzaRecipeDto(PizzaRecipeType.StandardPizza, [
            new StockDto(StockType.Dough, 1),      // Needs 2
            new StockDto(StockType.Tomatoes, 3),   // Needs 6
        ], 10);
        ComparableList<PizzaRecipeDto> recipes = [standardRecipe];

        var takenDough = new StockDto(StockType.Dough, 2);
        var takenTomatoes = new StockDto(StockType.Tomatoes, 6);

        var stockRepository = new Mock<IStockRepository>(MockBehavior.Strict);
        stockRepository.Setup(x => x.TakeStock(StockType.Dough, 2))
            .ReturnsAsync(takenDough);
        stockRepository.Setup(x => x.TakeStock(StockType.Tomatoes, 6))
            .ReturnsAsync(takenTomatoes);

        var service = GetService(stockRepository);

        // Act
        var actual = await service.GetStock(order, recipes);

        // Assert
        ComparableList<StockDto> expected = [takenDough, takenTomatoes];
        Assert.AreEqual(expected, actual);
        stockRepository.VerifyAll();
    }

    [TestMethod]
    public async Task HasInsufficientStock_EmptyOrZeroOrder_ReturnsFalse()
    {
        // Arrange
        var order = new PizzaOrder([
            new PizzaAmount(PizzaRecipeType.StandardPizza, 0),
        ]);
        ComparableList<PizzaRecipeDto> recipes = [];

        var stockRepository = new Mock<IStockRepository>(MockBehavior.Strict);
        var service = GetService(stockRepository);

        // Act
        var actual = await service.HasInsufficientStock(order, recipes);

        // Assert
        Assert.IsFalse(actual);
        stockRepository.VerifyAll();
    }
}
