namespace PizzaPlace.Models;

public record AutoRestockReportDto(
    List<StockDto> RestockedItems,
    int TotalUnitsRestocked,
    int ConsolidatedItemsCount,
    double EstimatedDeliverySavings,
    List<string> SpoilageSafeguardNotes,
    List<string> PopularityFactors,
    DateTimeOffset RestockedAt
);

public record PopularItemDto(string Name, int QuantityOrdered, double RevenueGenerated);

public record AnalyticsReportDto(
    int TotalOrdersPlaced,
    int TotalPizzasBaked,
    double TotalRevenue,
    List<PopularItemDto> TopPizzas,
    List<PopularItemDto> TopDrinks,
    List<PopularItemDto> TopSides,
    Dictionary<string, int> CurrentStockLevels,
    List<string> RestockRecommendations
);
