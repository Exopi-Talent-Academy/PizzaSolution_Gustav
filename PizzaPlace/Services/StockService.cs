using PizzaPlace.Models;
using PizzaPlace.Models.Types;
using PizzaPlace.Repositories;

namespace PizzaPlace.Services;

public class StockService(IStockRepository stockRepository) : IStockService
{
    public async Task<bool> HasInsufficientStock(PizzaOrder order, ComparableList<PizzaRecipeDto> recipeDtos)
    {
        var requiredStock = CalculateRequiredStock(order, recipeDtos);

        foreach (var (stockType, requiredAmount) in requiredStock)
        {
            var currentStock = await stockRepository.GetStock(stockType);
            if (currentStock.Amount < requiredAmount)
            {
                return true;
            }
        }

        return false;
    }

    public async Task<ComparableList<StockDto>> GetStock(PizzaOrder order, ComparableList<PizzaRecipeDto> recipeDtos)
    {
        var requiredStock = CalculateRequiredStock(order, recipeDtos);
        var takenStock = new ComparableList<StockDto>();

        foreach (var (stockType, requiredAmount) in requiredStock)
        {
            if (requiredAmount > 0)
            {
                var taken = await stockRepository.TakeStock(stockType, requiredAmount);
                takenStock.Add(taken);
            }
        }

        return takenStock;
    }

    private static Dictionary<StockType, int> CalculateRequiredStock(PizzaOrder order, ComparableList<PizzaRecipeDto> recipeDtos)
    {
        var required = new Dictionary<StockType, int>();

        foreach (var request in order.RequestedOrder)
        {
            if (request.Amount <= 0)
                continue;

            var recipe = recipeDtos.FirstOrDefault(x => x.RecipeType == request.PizzaType);
            if (recipe is null)
                continue;

            foreach (var ingredient in recipe.Ingredients)
            {
                var totalIngredientAmount = ingredient.Amount * request.Amount;
                if (required.TryGetValue(ingredient.StockType, out var currentAmount))
                {
                    required[ingredient.StockType] = currentAmount + totalIngredientAmount;
                }
                else
                {
                    required[ingredient.StockType] = totalIngredientAmount;
                }
            }
        }

        return required;
    }
}
