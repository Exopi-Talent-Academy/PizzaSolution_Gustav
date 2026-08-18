using PizzaPlace.Pizzas;

namespace PizzaPlace.Models;

public record OrderTrackingDto(
    Guid OrderId,
    string Status,
    double TotalCost,
    int EstimatedTimeMinutes,
    string ChosenOven,
    DateTimeOffset PlacedAt,
    DateTimeOffset? CompletedAt,
    List<Pizza>? PreparedPizzas,
    string? ErrorMessage = null
);
