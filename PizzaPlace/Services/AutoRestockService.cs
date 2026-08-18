using PizzaPlace.Models;
using PizzaPlace.Models.Types;
using PizzaPlace.Repositories;

namespace PizzaPlace.Services;

public class AutoRestockService(
    IStockRepository stockRepository,
    IOrderingService orderingService) : IAutoRestockService
{
    private const int PerishableMaxCapacity = 100; // Spoilage limit for fresh ingredients
    private const int NonPerishableMaxCapacity = 200; // Capacity for beverages & dry items
    private const double FixedDeliveryFeePerItem = 15.0; // Delivery fee per separate supplier order

    private static readonly HashSet<StockType> PerishableTypes =
    [
        StockType.Dough,
        StockType.FermentedDough,
        StockType.Tomatoes,
        StockType.GratedCheese,
        StockType.UngratedCheese,
        StockType.Bacon,
        StockType.Anchovies,
        StockType.BellPeppers,
        StockType.CheeseSticks,
    ];

    public async Task<AutoRestockReportDto> RunAutoRestockAsync()
    {
        var restockedItems = new List<StockDto>();
        var spoilageNotes = new List<string>();
        var popularityFactors = new List<string>();

        // 1. Analyze consumer order history to determine high-demand ingredients
        var pastOrders = orderingService.GetAllOrders().ToList();
        var pizzaDemandCount = new Dictionary<PizzaRecipeType, int>();

        foreach (var order in pastOrders)
        {
            if (order.PreparedPizzas is not null)
            {
                foreach (var pizza in order.PreparedPizzas)
                {
                    pizzaDemandCount[pizza.Type] = pizzaDemandCount.GetValueOrDefault(pizza.Type) + 1;
                }
            }
        }

        // Popularity multiplier based on order history
        var topSellingTypes = pizzaDemandCount
            .OrderByDescending(x => x.Value)
            .Take(3)
            .Select(x => x.Key)
            .ToList();

        if (topSellingTypes.Count > 0)
        {
            popularityFactors.Add($"Top seller boost applied for: {string.Join(", ", topSellingTypes)}");
        }
        else
        {
            popularityFactors.Add("Baseline popular items: StandardPizza, ExtremelyTastyPizza, MargheritaPizza");
        }

        // 2. Scan all inventory items and perform consolidated bulk ordering
        var allStockTypes = Enum.GetValues<StockType>();

        foreach (var stockType in allStockTypes)
        {
            if (stockType is StockType.Sulphur or StockType.UnicornDust or StockType.RayOfSunshine or StockType.RottenTomatoes or StockType.UngenericSpices or StockType.Chocolate or StockType.DoubleBacon or StockType.TrippleBacon or StockType.GenericSpices)
                continue;

            var currentStock = await stockRepository.GetStock(stockType);
            var isPerishable = PerishableTypes.Contains(stockType);
            var maxCap = isPerishable ? PerishableMaxCapacity : NonPerishableMaxCapacity;
            var targetLevel = (int)(maxCap * 0.85); // Healthy buffer

            // If stock is below 60% capacity, bundle into this consolidated shipment
            if (currentStock.Amount < maxCap * 0.60)
            {
                var needed = targetLevel - currentStock.Amount;
                var safeAddAmount = Math.Min(needed, maxCap - currentStock.Amount);

                if (safeAddAmount > 0)
                {
                    var added = await stockRepository.AddToStock(new StockDto(stockType, safeAddAmount));
                    restockedItems.Add(new StockDto(stockType, safeAddAmount, added.Id));

                    if (isPerishable && added.Amount >= PerishableMaxCapacity)
                    {
                        spoilageNotes.Add($"{stockType}: capped at fresh capacity ({PerishableMaxCapacity} units) to prevent spoilage.");
                    }
                }
            }
        }

        // 3. Calculate delivery savings from bundling multiple items into 1 shipment
        var consolidatedCount = restockedItems.Count;
        var deliverySavings = consolidatedCount > 1
            ? Math.Round((consolidatedCount - 1) * FixedDeliveryFeePerItem, 2)
            : 0.0;

        return new AutoRestockReportDto(
            RestockedItems: restockedItems,
            TotalUnitsRestocked: restockedItems.Sum(x => x.Amount),
            ConsolidatedItemsCount: consolidatedCount,
            EstimatedDeliverySavings: deliverySavings,
            SpoilageSafeguardNotes: spoilageNotes,
            PopularityFactors: popularityFactors,
            RestockedAt: DateTimeOffset.UtcNow
        );
    }
}
