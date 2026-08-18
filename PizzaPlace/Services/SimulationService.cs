using PizzaPlace.Models;
using PizzaPlace.Models.Types;
using PizzaPlace.Repositories;

namespace PizzaPlace.Services;

public class SimulationService : ISimulationService
{
    private readonly IOrderingService _orderingService;
    private readonly IStockRepository _stockRepository;
    private readonly IAutoRestockService _autoRestockService;
    private readonly IOrderRepository? _orderRepository;

    public SimulationService(
        IOrderingService orderingService,
        IStockRepository stockRepository,
        IAutoRestockService autoRestockService,
        IOrderRepository? orderRepository = null)
    {
        _orderingService = orderingService;
        _stockRepository = stockRepository;
        _autoRestockService = autoRestockService;
        _orderRepository = orderRepository;
    }

    public async Task<SimulationResultDto> SimulateDaysAsync(int days)
    {
        if (days <= 0) days = 1;
        if (days > 30) days = 30; // Safety cap

        var totalOrders = 0;
        var totalPizzas = 0;
        var totalRevenue = 0.0;
        var totalRestocks = 0;
        var dayLogs = new List<string>();

        var random = new Random(42 + days);

        // Typical customer habits distribution
        var popularPizzas = new[]
        {
            (PizzaRecipeType.PepperoniPizza, 0.30),
            (PizzaRecipeType.MargheritaPizza, 0.25),
            (PizzaRecipeType.StandardPizza, 0.20),
            (PizzaRecipeType.HawaiianPizza, 0.10),
            (PizzaRecipeType.QuattroFormaggiPizza, 0.08),
            (PizzaRecipeType.VeggieDelightPizza, 0.05),
            (PizzaRecipeType.SpicyInfernoPizza, 0.02)
        };

        for (int day = 1; day <= days; day++)
        {
            var dayOrdersCount = random.Next(8, 14); // 8 to 13 orders per day
            var dayPizzasCount = 0;
            var dayRevenue = 0.0;
            var restockedToday = false;

            for (int o = 0; o < dayOrdersCount; o++)
            {
                // Generate realistic order items
                var items = new List<PizzaAmount>();
                var orderPizzaCount = random.Next(1, 4); // 1 to 3 pizzas per customer order

                for (int p = 0; p < orderPizzaCount; p++)
                {
                    var roll = random.NextDouble();
                    var cumulative = 0.0;
                    var chosenType = PizzaRecipeType.PepperoniPizza;

                    foreach (var (type, weight) in popularPizzas)
                    {
                        cumulative += weight;
                        if (roll <= cumulative)
                        {
                            chosenType = type;
                            break;
                        }
                    }

                    var existing = items.FirstOrDefault(i => i.PizzaType == chosenType);
                    if (existing is not null)
                    {
                        items.Remove(existing);
                        items.Add(new PizzaAmount(chosenType, (ushort)(existing.Amount + 1)));
                    }
                    else
                    {
                        items.Add(new PizzaAmount(chosenType, 1));
                    }
                }

                var pizzaOrder = new PizzaOrder(new ComparableList<PizzaAmount>(items));

                try
                {
                    var receipt = await _orderingService.PlaceOrderAsync(pizzaOrder);
                    await MarkOrderAsDone(receipt.OrderId);
                    dayOrdersCount++;
                    dayPizzasCount += items.Sum(i => i.Amount);
                    dayRevenue += receipt.TotalCost;
                    totalOrders++;
                }
                catch (PizzaException)
                {
                    // Stock ran low -> Customer habit triggered emergency restock
                    await _autoRestockService.RunAutoRestockAsync();
                    totalRestocks++;
                    restockedToday = true;

                    // Retry placing order after restock
                    try
                    {
                        var receipt = await _orderingService.PlaceOrderAsync(pizzaOrder);
                        await MarkOrderAsDone(receipt.OrderId);
                        dayPizzasCount += items.Sum(i => i.Amount);
                        dayRevenue += receipt.TotalCost;
                        totalOrders++;
                    }
                    catch
                    {
                        // Ignore if extreme edge case
                    }
                }
            }

            // Overnight habit: Daily automated restock if needed
            var restockReport = await _autoRestockService.RunAutoRestockAsync();
            if (restockReport.TotalUnitsRestocked > 0 && !restockedToday)
            {
                totalRestocks++;
            }

            totalPizzas += dayPizzasCount;
            totalRevenue += dayRevenue;

            var dayName = GetDayName(day);
            var restockNote = restockedToday ? "📦 Daytime auto-restock triggered." : "✅ Overnight inventory replenished.";
            dayLogs.Add($"📅 {dayName}: Processed {dayOrdersCount} customer orders (${dayRevenue:F2} revenue, {dayPizzasCount} pizzas baked). {restockNote}");
        }

        return new SimulationResultDto(
            DaysSimulated: days,
            TotalOrdersCreated: totalOrders,
            TotalPizzasBaked: totalPizzas,
            TotalRevenueGenerated: Math.Round(totalRevenue, 2),
            RestocksPerformed: totalRestocks,
            DayLogs: dayLogs
        );
    }

    private async Task MarkOrderAsDone(Guid orderId)
    {
        if (_orderRepository is not null)
        {
            var existing = await _orderRepository.GetOrderAsync(orderId);
            if (existing is not null)
            {
                await _orderRepository.UpdateOrderAsync(existing with
                {
                    Status = "Ready",
                    CompletedAt = DateTimeOffset.UtcNow
                });
            }
        }
    }

    private static string GetDayName(int dayIndex)
    {
        var days = new[] { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday (Dinner Rush)", "Saturday (Weekend)", "Sunday (Family Feast)" };
        return days[(dayIndex - 1) % days.Length];
    }
}
