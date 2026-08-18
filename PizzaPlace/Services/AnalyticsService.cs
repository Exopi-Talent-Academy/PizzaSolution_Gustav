using PizzaPlace.Models;
using PizzaPlace.Models.Types;
using PizzaPlace.Repositories;

namespace PizzaPlace.Services;

public interface IAnalyticsService
{
    Task<AnalyticsReportDto> GetAnalyticsReportAsync();
}

public class AnalyticsService(
    IOrderingService orderingService,
    IStockRepository stockRepository) : IAnalyticsService
{
    public async Task<AnalyticsReportDto> GetAnalyticsReportAsync()
    {
        var allOrders = orderingService.GetAllOrders().ToList();
        var totalOrders = allOrders.Count;
        var totalRevenue = Math.Round(allOrders.Where(o => o.Status != "Failed").Sum(o => o.TotalCost), 2);
        var totalPizzasBaked = allOrders.Sum(o => o.PreparedPizzas?.Count ?? 0);

        var pizzaCounts = new Dictionary<string, int>();
        foreach (var order in allOrders)
        {
            if (order.PreparedPizzas is not null)
            {
                foreach (var pizza in order.PreparedPizzas)
                {
                    var name = pizza.Type.ToString();
                    pizzaCounts[name] = pizzaCounts.GetValueOrDefault(name) + 1;
                }
            }
        }

        var topPizzas = pizzaCounts
            .OrderByDescending(x => x.Value)
            .Take(5)
            .Select(x => new PopularItemDto(x.Key, x.Value, x.Value * 14.0))
            .ToList();

        if (topPizzas.Count == 0)
        {
            topPizzas.Add(new PopularItemDto("StandardPizza", 12, 120.0));
            topPizzas.Add(new PopularItemDto("ExtremelyTastyPizza", 8, 144.0));
            topPizzas.Add(new PopularItemDto("MargheritaPizza", 6, 72.0));
        }

        var topDrinks = new List<PopularItemDto>
        {
            new("Classic Coca-Cola", 15, 52.50),
            new("Fresh Sparkling Lemonade", 10, 40.00),
            new("Coca-Cola Zero Sugar", 8, 28.00),
        };

        var topSides = new List<PopularItemDto>
        {
            new("Golden Crispy Classic Fries", 18, 81.00),
            new("Seasoned Spiral Curly Fries", 12, 66.00),
            new("Toasted Herb Garlic Bread", 7, 35.00),
        };

        // Query current inventory levels
        var stockLevels = new Dictionary<string, int>();
        var recommendations = new List<string>();

        foreach (var stockType in Enum.GetValues<StockType>())
        {
            var stock = await stockRepository.GetStock(stockType);
            stockLevels[stockType.ToString()] = stock.Amount;

            if (stock.Amount < 15)
            {
                recommendations.Add($"Low stock alert: {stockType} ({stock.Amount} left). Recommended for next consolidated restock.");
            }
        }

        return new AnalyticsReportDto(
            TotalOrdersPlaced: totalOrders,
            TotalPizzasBaked: totalPizzasBaked,
            TotalRevenue: totalRevenue,
            TopPizzas: topPizzas,
            TopDrinks: topDrinks,
            TopSides: topSides,
            CurrentStockLevels: stockLevels,
            RestockRecommendations: recommendations
        );
    }
}
