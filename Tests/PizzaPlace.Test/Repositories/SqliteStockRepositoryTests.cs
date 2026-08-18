using PizzaPlace.Models;
using PizzaPlace.Models.Types;
using PizzaPlace.Repositories;

namespace PizzaPlace.Test.Repositories;

[TestClass]
public class SqliteStockRepositoryTests
{
    private string _dbPath = string.Empty;
    private StockRepository _repository = null!;

    [TestInitialize]
    public void Setup()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"test_stock_{Guid.NewGuid():N}.db");
        _repository = new StockRepository($"Data Source={_dbPath}");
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
    public async Task AddToStock_AndGetStock_PersistsCorrectly()
    {
        // Act
        var added = await _repository.AddToStock(new StockDto(StockType.Dough, 15));
        var retrieved = await _repository.GetStock(StockType.Dough);

        // Assert
        Assert.IsTrue(added.Id > 0);
        Assert.AreEqual(15, retrieved.Amount);
        Assert.AreEqual(StockType.Dough, retrieved.StockType);
    }

    [TestMethod]
    public async Task AddToStock_AccumulatesQuantities()
    {
        // Act
        await _repository.AddToStock(new StockDto(StockType.Tomatoes, 10));
        await _repository.AddToStock(new StockDto(StockType.Tomatoes, 25));
        var retrieved = await _repository.GetStock(StockType.Tomatoes);

        // Assert
        Assert.AreEqual(35, retrieved.Amount);
    }

    [TestMethod]
    public async Task TakeStock_DecreasesStockAndReturnsTaken()
    {
        // Arrange
        await _repository.AddToStock(new StockDto(StockType.GratedCheese, 20));

        // Act
        var taken = await _repository.TakeStock(StockType.GratedCheese, 8);
        var remaining = await _repository.GetStock(StockType.GratedCheese);

        // Assert
        Assert.AreEqual(8, taken.Amount);
        Assert.AreEqual(12, remaining.Amount);
    }

    [TestMethod]
    public async Task TakeStock_WhenInsufficient_ThrowsPizzaException()
    {
        // Arrange
        await _repository.AddToStock(new StockDto(StockType.Bacon, 3));

        // Act & Assert
        var ex = await Assert.ThrowsExceptionAsync<PizzaException>(() => _repository.TakeStock(StockType.Bacon, 10));
        Assert.AreEqual("Not enough stock to take the given amount.", ex.Message);
    }

    [TestMethod]
    public async Task EnsureWorkspaceDatabaseFileCreated()
    {
        var localDbPath = @"C:\Users\Gustav Fausing\Desktop\pizzasolution\PizzaPlace\pizzaplace.db";
        var stockRepo = new StockRepository($"Data Source={localDbPath}");
        var recipeRepo = new RecipeRepository($"Data Source={localDbPath}");

        await stockRepo.AddToStock(new StockDto(StockType.Dough, 50));
        await stockRepo.AddToStock(new StockDto(StockType.Tomatoes, 100));
        await stockRepo.AddToStock(new StockDto(StockType.GratedCheese, 50));
        await stockRepo.AddToStock(new StockDto(StockType.GenericSpices, 30));

        await recipeRepo.AddStandardRecipes();

        Assert.IsTrue(File.Exists(localDbPath));
    }
}
