namespace PizzaPlace.Models;

public record OrderReceiptDto(
    Guid OrderId,
    string Status,
    double TotalCost,
    int EstimatedTimeMinutes,
    string ChosenOven,
    DateTimeOffset PlacedAt
);
