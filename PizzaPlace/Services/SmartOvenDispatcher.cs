using PizzaPlace.Factories;
using PizzaPlace.Models;

namespace PizzaPlace.Services;

public class SmartOvenDispatcher(
    NormalPizzaOven normalOven,
    AssemblyLinePizzaOven assemblyLineOven,
    GiantRevolvingPizzaOven giantRevolvingOven) : ISmartOvenDispatcher
{
    public (IPizzaOven Oven, int EstimatedMinutes, string OvenName) SelectBestOven(ComparableList<PizzaPrepareOrder> prepareOrders)
    {
        var normalTime = EstimateNormalOvenTime(prepareOrders);
        var assemblyTime = EstimateAssemblyLineTime(prepareOrders);
        var giantTime = EstimateGiantRevolvingTime(prepareOrders);

        var minTime = Math.Min(normalTime, Math.Min(assemblyTime, giantTime));

        if (minTime == giantTime)
            return (giantRevolvingOven, giantTime, "GiantRevolvingPizzaOven");

        if (minTime == normalTime)
            return (normalOven, normalTime, "NormalPizzaOven");

        return (assemblyLineOven, assemblyTime, "AssemblyLinePizzaOven");
    }

    public static int EstimateNormalOvenTime(ComparableList<PizzaPrepareOrder> prepareOrders)
    {
        var individualCookingTimes = prepareOrders
            .SelectMany(order => Enumerable.Repeat(order.RecipeDto.CookingTimeMinutes, order.OrderAmount))
            .ToList();

        if (individualCookingTimes.Count == 0)
            return 0;

        var totalTime = 0;
        foreach (var chunk in individualCookingTimes.Chunk(4))
        {
            totalTime += chunk.Max();
        }

        return totalTime;
    }

    public static int EstimateAssemblyLineTime(ComparableList<PizzaPrepareOrder> prepareOrders)
    {
        if (prepareOrders.Count == 0)
            return 0;

        var totalTime = 0;
        foreach (var order in prepareOrders.Where(x => x.OrderAmount > 0))
        {
            var currentTime = order.RecipeDto.CookingTimeMinutes + AssemblyLinePizzaOven.SetupTimeMinutes;
            for (var i = 0; i < order.OrderAmount; i++)
            {
                totalTime += currentTime;
                currentTime = Math.Max(currentTime - AssemblyLinePizzaOven.SubsequentPizzaTimeSavingsInMinutes, AssemblyLinePizzaOven.MinimumCookingTimeMinutes);
            }
        }

        return totalTime;
    }

    public static int EstimateGiantRevolvingTime(ComparableList<PizzaPrepareOrder> prepareOrders)
    {
        var validOrders = prepareOrders.Where(x => x.OrderAmount > 0).ToList();
        if (validOrders.Count == 0)
            return 0;

        var totalTime = 0;
        var grouped = validOrders.GroupBy(x => x.RecipeDto.CookingTimeMinutes);

        foreach (var group in grouped)
        {
            var totalPizzasInGroup = group.Sum(x => x.OrderAmount);
            var batches = (int)Math.Ceiling((double)totalPizzasInGroup / 120);
            totalTime += batches * group.Key;
        }

        return totalTime;
    }
}
