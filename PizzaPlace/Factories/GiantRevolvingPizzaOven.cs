using PizzaPlace.Models;
using PizzaPlace.Pizzas;

namespace PizzaPlace.Factories;

/// <summary>
/// Produces pizza on one giant revolving surface. Downside is, that all pizzas must have the same cooking time, when prepared at the same time.
/// </summary>
public class GiantRevolvingPizzaOven(TimeProvider timeProvider) : PizzaOven(timeProvider)
{
    private const int GiantRevolvingPizzaOvenCapacity = 120;

    protected override int Capacity => GiantRevolvingPizzaOvenCapacity;

    protected override void PlanPizzaMaking(IEnumerable<(PizzaRecipeDto Recipe, Guid Guid)> recipeOrders)
    {
        var groupedByCookingTime = recipeOrders.GroupBy(x => x.Recipe.CookingTimeMinutes);

        foreach (var group in groupedByCookingTime)
        {
            var cookingTime = group.Key;
            var chunks = group.Chunk(GiantRevolvingPizzaOvenCapacity);

            foreach (var chunk in chunks)
            {
                foreach (var (recipe, guid) in chunk)
                {
                    _pizzaQueue.Enqueue((MakePizza(recipe), guid));
                }

                var emptySpots = GiantRevolvingPizzaOvenCapacity - chunk.Length;
                for (var i = 0; i < emptySpots; i++)
                {
                    _pizzaQueue.Enqueue((MakeEmptySpot(cookingTime), Guid.NewGuid()));
                }
            }
        }
    }

    private Func<Task<Pizza?>> MakePizza(PizzaRecipeDto recipe) => async () =>
    {
        await CookPizza(recipe.CookingTimeMinutes);
        return GetPizza(recipe.RecipeType);
    };

    private Func<Task<Pizza?>> MakeEmptySpot(int cookingTimeMinutes) => async () =>
    {
        await CookPizza(cookingTimeMinutes);
        return null;
    };
}
