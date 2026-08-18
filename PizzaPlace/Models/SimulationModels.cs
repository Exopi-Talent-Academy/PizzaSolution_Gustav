namespace PizzaPlace.Models;

public record SimulationRequestDto(int Days = 1);

public record SimulationResultDto(
    int DaysSimulated,
    int TotalOrdersCreated,
    int TotalPizzasBaked,
    double TotalRevenueGenerated,
    int RestocksPerformed,
    List<string> DayLogs
);
