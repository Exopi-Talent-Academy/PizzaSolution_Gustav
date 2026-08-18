using PizzaPlace.Models;
using PizzaPlace.Pizzas;

namespace PizzaPlace.Factories;

/// <summary>
/// Producing one line of pizza. 
/// Taking 7 minutes to setup - and then 5 minutes less for every subsequent pizza of the same recipe type to a minimum of 4 minutes.
/// </summary>
public class AssemblyLinePizzaOven(TimeProvider timeProvider) : PizzaOven(timeProvider)
{
    private const int AssemblyLineCapacity = 1;
    public const int SetupTimeMinutes = 7;
    public const int SubsequentPizzaTimeSavingsInMinutes = 5;
    public const int MinimumCookingTimeMinutes = 4;

    protected override int Capacity => AssemblyLineCapacity;

    protected override void PlanPizzaMaking(IEnumerable<(PizzaRecipeDto Recipe, Guid Guid)> recipeOrders)
    {
        var groupedByType = recipeOrders.GroupBy(x => x.Recipe.RecipeType);

        foreach (var group in groupedByType)
        {
            var currentCookingTime = group.First().Recipe.CookingTimeMinutes + SetupTimeMinutes;

            foreach (var (recipe, guid) in group)
            {
                _pizzaQueue.Enqueue((MakePizza(recipe, currentCookingTime), guid));
                currentCookingTime = Math.Max(currentCookingTime - SubsequentPizzaTimeSavingsInMinutes, MinimumCookingTimeMinutes);
            }
        }
    }

    private Func<Task<Pizza?>> MakePizza(PizzaRecipeDto recipe, int cookingTimeMinutes) => async () =>
    {
        await CookPizza(cookingTimeMinutes);
        return GetPizza(recipe.RecipeType);
    };
}
