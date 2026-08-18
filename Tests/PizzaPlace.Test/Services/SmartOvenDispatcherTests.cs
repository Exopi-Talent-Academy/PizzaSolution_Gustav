using PizzaPlace.Factories;
using PizzaPlace.Models;
using PizzaPlace.Models.Types;
using PizzaPlace.Services;

namespace PizzaPlace.Test.Services;

[TestClass]
public class SmartOvenDispatcherTests
{
    private static SmartOvenDispatcher GetDispatcher()
    {
        var timeProvider = TimeProvider.System;
        return new SmartOvenDispatcher(
            new NormalPizzaOven(timeProvider),
            new AssemblyLinePizzaOven(timeProvider),
            new GiantRevolvingPizzaOven(timeProvider)
        );
    }

    [TestMethod]
    public void SelectBestOven_SinglePizza_SelectsNormalOrFastestOven()
    {
        // Arrange
        var dispatcher = GetDispatcher();
        var standardRecipe = new PizzaRecipeDto(PizzaRecipeType.StandardPizza, [], 10);
        ComparableList<PizzaPrepareOrder> prepareOrders = [
            new PizzaPrepareOrder(standardRecipe, 1)
        ];

        // Act
        var (oven, estimatedMinutes, ovenName) = dispatcher.SelectBestOven(prepareOrders);

        // Assert: 1 pizza takes 10 min in Normal or Giant, but 17 min on Assembly Line (due to 7 min setup)
        Assert.AreEqual(10, estimatedMinutes);
        Assert.IsTrue(ovenName == "NormalPizzaOven" || ovenName == "GiantRevolvingPizzaOven");
    }

    [TestMethod]
    public void SelectBestOven_LargeBatch_SelectsGiantRevolvingOven()
    {
        // Arrange
        var dispatcher = GetDispatcher();
        var standardRecipe = new PizzaRecipeDto(PizzaRecipeType.StandardPizza, [], 10);
        ComparableList<PizzaPrepareOrder> prepareOrders = [
            new PizzaPrepareOrder(standardRecipe, 100)
        ];

        // Act
        var (oven, estimatedMinutes, ovenName) = dispatcher.SelectBestOven(prepareOrders);

        // Assert: Giant revolving oven cooks 100 pizzas simultaneously in 10 minutes!
        // Normal oven would take 25 batches * 10 = 250 min.
        // Assembly line would take 17 + 12 + 7 + (97 * 4) = 424 min.
        Assert.AreEqual("GiantRevolvingPizzaOven", ovenName);
        Assert.AreEqual(10, estimatedMinutes);
    }

    [TestMethod]
    public void EstimateTimes_CalculateCorrectDurations()
    {
        // Arrange
        var recipe = new PizzaRecipeDto(PizzaRecipeType.StandardPizza, [], 10);
        ComparableList<PizzaPrepareOrder> orders = [new PizzaPrepareOrder(recipe, 5)];

        // Act & Assert
        // Normal oven (capacity 4): 4 pizzas in batch 1 (10 min) + 1 pizza in batch 2 (10 min) = 20 min
        Assert.AreEqual(20, SmartOvenDispatcher.EstimateNormalOvenTime(orders));

        // Assembly line: 17 + 12 + 7 + 4 + 4 = 44 min
        Assert.AreEqual(44, SmartOvenDispatcher.EstimateAssemblyLineTime(orders));

        // Giant revolving: 5 pizzas fits in 1 batch (capacity 120) = 10 min
        Assert.AreEqual(10, SmartOvenDispatcher.EstimateGiantRevolvingTime(orders));
    }
}
