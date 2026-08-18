using PizzaPlace.Models;
using PizzaPlace.Models.Types;

namespace PizzaPlace.Repositories;

public class FakeRecipeRepository : FakeDatabase<PizzaRecipeDto>, IRecipeRepository
{
    private static readonly object _lock = new();

    public Task<long> AddRecipe(PizzaRecipeDto recipe)
    {
        lock (_lock)
        {
            if (Get(x => x.RecipeType == recipe.RecipeType).Any())
                throw new PizzaException($"Recipe already added for {recipe.RecipeType}.");

            var id = Insert(recipe);
            return Task.FromResult(id);
        }
    }

    public Task<PizzaRecipeDto> GetRecipe(PizzaRecipeType recipeType)
    {
        var recipe = Get(x => x.RecipeType == recipeType)
            .FirstOrDefault() ?? throw new PizzaException($"Recipe does not exists of type {recipeType}.");

        return Task.FromResult(recipe);
    }

    public Task UpdateRecipe(PizzaRecipeDto recipe)
    {
        lock (_lock)
        {
            var existing = Get(x => x.RecipeType == recipe.RecipeType).FirstOrDefault()
                ?? throw new PizzaException($"Recipe does not exists of type {recipe.RecipeType}.");

            var updated = recipe with { Id = existing.Id };
            Update(updated, existing.Id);
            return Task.CompletedTask;
        }
    }

    public Task AddStandardRecipes()
    {
        if (Get(_ => true).Any())
            return Task.CompletedTask;

        foreach (var recipe in GetStandardRecipes())
            AddRecipe(recipe).GetAwaiter().GetResult();

        return Task.CompletedTask;

        static List<PizzaRecipeDto> GetStandardRecipes() =>
        [
            new PizzaRecipeDto(PizzaRecipeType.StandardPizza, [
                new StockDto(StockType.Dough, 1),
                new StockDto(StockType.Tomatoes, 2),
                new StockDto(StockType.GratedCheese, 1),
                new StockDto(StockType.Oregano, 1)
            ], 10),
            new PizzaRecipeDto(PizzaRecipeType.ExtremelyTastyPizza, [
                new StockDto(StockType.FermentedDough, 1),
                new StockDto(StockType.Tomatoes, 2),
                new StockDto(StockType.GratedCheese, 1),
                new StockDto(StockType.Basil, 1),
                new StockDto(StockType.GarlicPowder, 1),
                new StockDto(StockType.Bacon, 1)
            ], 10),
        ];
    }
}
