using Microsoft.AspNetCore.Mvc;
using PizzaPlace.Controllers;
using PizzaPlace.Models;
using PizzaPlace.Models.Types;
using PizzaPlace.Repositories;

namespace PizzaPlace.Test.Controllers;

[TestClass]
public class RecipeControllerTests
{
    private static RecipeController GetController(Mock<IRecipeRepository> recipeRepository) =>
        new(recipeRepository.Object);

    [TestMethod]
    public async Task AddRecipe_ReturnsOkWithId()
    {
        // Arrange
        var recipe = new PizzaRecipeDto(PizzaRecipeType.MargheritaPizza, [
            new StockDto(StockType.Dough, 1),
            new StockDto(StockType.Tomatoes, 2),
            new StockDto(StockType.GratedCheese, 1),
        ], 8);

        var recipeRepository = new Mock<IRecipeRepository>(MockBehavior.Strict);
        recipeRepository.Setup(x => x.AddRecipe(recipe))
            .ReturnsAsync(42);

        var controller = GetController(recipeRepository);

        // Act
        var result = await controller.AddRecipe(recipe);

        // Assert
        Assert.IsInstanceOfType<OkObjectResult>(result);
        recipeRepository.VerifyAll();
    }

    [TestMethod]
    public async Task GetRecipe_ReturnsOkWithRecipe()
    {
        // Arrange
        var recipe = new PizzaRecipeDto(PizzaRecipeType.MargheritaPizza, [
            new StockDto(StockType.Dough, 1),
        ], 8);

        var recipeRepository = new Mock<IRecipeRepository>(MockBehavior.Strict);
        recipeRepository.Setup(x => x.GetRecipe(PizzaRecipeType.MargheritaPizza))
            .ReturnsAsync(recipe);

        var controller = GetController(recipeRepository);

        // Act
        var result = await controller.GetRecipe(PizzaRecipeType.MargheritaPizza);

        // Assert
        Assert.IsInstanceOfType<OkObjectResult>(result);
        var okResult = result as OkObjectResult;
        Assert.AreEqual(recipe, okResult?.Value);
        recipeRepository.VerifyAll();
    }

    [TestMethod]
    public async Task UpdateRecipe_CallsRepository_ReturnsOk()
    {
        // Arrange
        var updatedRecipe = new PizzaRecipeDto(PizzaRecipeType.StandardPizza, [
            new StockDto(StockType.Dough, 2),
        ], 12);

        var recipeRepository = new Mock<IRecipeRepository>(MockBehavior.Strict);
        recipeRepository.Setup(x => x.UpdateRecipe(updatedRecipe))
            .Returns(Task.CompletedTask);

        var controller = GetController(recipeRepository);

        // Act
        var result = await controller.UpdateRecipe(updatedRecipe);

        // Assert
        Assert.IsInstanceOfType<OkObjectResult>(result);
        var okResult = result as OkObjectResult;
        Assert.AreEqual(updatedRecipe, okResult?.Value);
        recipeRepository.VerifyAll();
    }

    [TestMethod]
    public async Task AddStandardRecipes_CallsRepository_ReturnsOk()
    {
        // Arrange
        var recipeRepository = new Mock<IRecipeRepository>(MockBehavior.Strict);
        recipeRepository.Setup(x => x.AddStandardRecipes())
            .Returns(Task.CompletedTask);

        var controller = GetController(recipeRepository);

        // Act
        var result = await controller.AddStandardRecipes();

        // Assert
        Assert.IsInstanceOfType<OkObjectResult>(result);
        recipeRepository.VerifyAll();
    }
}
