using PizzaPlace.Models;
using PizzaPlace.Models.Types;
using PizzaPlace.Repositories;

namespace PizzaPlace.Test.Repositories;

[TestClass]
public class SqliteRecipeRepositoryTests
{
    private string _dbPath = string.Empty;
    private RecipeRepository _repository = null!;

    [TestInitialize]
    public void Setup()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"test_recipe_{Guid.NewGuid():N}.db");
        _repository = new RecipeRepository($"Data Source={_dbPath}");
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
    public async Task AddRecipe_AndGetRecipe_PersistsCorrectly()
    {
        // Arrange
        var recipe = new PizzaRecipeDto(PizzaRecipeType.MargheritaPizza, [
            new StockDto(StockType.Dough, 1),
            new StockDto(StockType.Tomatoes, 2),
            new StockDto(StockType.GratedCheese, 1),
        ], 12);

        // Act
        var id = await _repository.AddRecipe(recipe);
        var retrieved = await _repository.GetRecipe(PizzaRecipeType.MargheritaPizza);

        // Assert
        Assert.IsTrue(id > 0);
        Assert.AreEqual(recipe.RecipeType, retrieved.RecipeType);
        Assert.AreEqual(recipe.CookingTimeMinutes, retrieved.CookingTimeMinutes);
        Assert.AreEqual(recipe.Ingredients.Count, retrieved.Ingredients.Count);
    }

    [TestMethod]
    public async Task UpdateRecipe_UpdatesDatabaseRecord()
    {
        // Arrange
        var initialRecipe = new PizzaRecipeDto(PizzaRecipeType.PepperoniPizza, [
            new StockDto(StockType.Dough, 1),
        ], 10);
        await _repository.AddRecipe(initialRecipe);

        var updatedRecipe = new PizzaRecipeDto(PizzaRecipeType.PepperoniPizza, [
            new StockDto(StockType.Dough, 2),
            new StockDto(StockType.Bacon, 3),
        ], 14);

        // Act
        await _repository.UpdateRecipe(updatedRecipe);
        var retrieved = await _repository.GetRecipe(PizzaRecipeType.PepperoniPizza);

        // Assert
        Assert.AreEqual(14, retrieved.CookingTimeMinutes);
        Assert.AreEqual(2, retrieved.Ingredients.Count);
    }

    [TestMethod]
    public async Task AddStandardRecipes_SeedsInitialRecipes()
    {
        // Act
        await _repository.AddStandardRecipes();
        var standard = await _repository.GetRecipe(PizzaRecipeType.StandardPizza);
        var tasty = await _repository.GetRecipe(PizzaRecipeType.ExtremelyTastyPizza);

        // Assert
        Assert.IsNotNull(standard);
        Assert.IsNotNull(tasty);
    }
}
