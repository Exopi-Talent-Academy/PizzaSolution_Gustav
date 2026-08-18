using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using PizzaPlace.Factories;
using PizzaPlace.Models;
using PizzaPlace.Models.Types;
using PizzaPlace.Pizzas;
using PizzaPlace.Repositories;

namespace PizzaPlace.Services;

public class OrderingService : IOrderingService
{
    private readonly IStockService _stockService;
    private readonly IRecipeService _recipeService;
    private readonly IPizzaOven? _pizzaOven;
    private readonly IMenuService? _menuService;
    private readonly ISmartOvenDispatcher? _smartOvenDispatcher;
    private readonly IOrderRepository? _orderRepository;
    private readonly TimeProvider _timeProvider;

    private static readonly ConcurrentDictionary<Guid, OrderTrackingDto> _orderTracker = new();

    [ActivatorUtilitiesConstructor]
    public OrderingService(
        IStockService stockService,
        IRecipeService recipeService,
        IMenuService menuService,
        ISmartOvenDispatcher smartOvenDispatcher,
        IOrderRepository orderRepository,
        TimeProvider timeProvider)
    {
        _stockService = stockService;
        _recipeService = recipeService;
        _menuService = menuService;
        _smartOvenDispatcher = smartOvenDispatcher;
        _orderRepository = orderRepository;
        _timeProvider = timeProvider;
    }

    public OrderingService(
        IStockService stockService,
        IRecipeService recipeService,
        IPizzaOven pizzaOven,
        IMenuService menuService,
        ISmartOvenDispatcher smartOvenDispatcher,
        TimeProvider timeProvider)
    {
        _stockService = stockService;
        _recipeService = recipeService;
        _pizzaOven = pizzaOven;
        _menuService = menuService;
        _smartOvenDispatcher = smartOvenDispatcher;
        _timeProvider = timeProvider;
    }

    public OrderingService(
        IStockService stockService,
        IRecipeService recipeService,
        IPizzaOven pizzaOven)
    {
        _stockService = stockService;
        _recipeService = recipeService;
        _pizzaOven = pizzaOven;
        _timeProvider = TimeProvider.System;
    }

    public async Task<OrderReceiptDto> PlaceOrderAsync(PizzaOrder order)
    {
        var recipes = await _recipeService.GetPizzaRecipes(order);
        if (await _stockService.HasInsufficientStock(order, recipes))
            throw new PizzaException("Unable to take in order. Insufficient stock.");

        var stock = await _stockService.GetStock(order, recipes);

        var prepareOrder = order.RequestedOrder
            .GroupBy(x => x.PizzaType)
            .Select(x => new PizzaPrepareOrder(GetPizzaRecipe(x.Key, recipes), x.Aggregate(0, (total, request) => total + request.Amount)))
            .ToComparableList();

        // Determine optimal oven and calculate estimated cooking time
        IPizzaOven selectedOven;
        int estimatedMinutes;
        string ovenName;

        if (_smartOvenDispatcher is not null)
        {
            (selectedOven, estimatedMinutes, ovenName) = _smartOvenDispatcher.SelectBestOven(prepareOrder);
        }
        else if (_pizzaOven is not null)
        {
            selectedOven = _pizzaOven;
            estimatedMinutes = prepareOrder.Sum(x => x.RecipeDto.CookingTimeMinutes * x.OrderAmount);
            ovenName = selectedOven.GetType().Name;
        }
        else
        {
            throw new InvalidOperationException("No pizza oven or dispatcher configured.");
        }

        // Calculate total cost using active menu
        var totalCost = CalculateTotalCost(order);
        var orderId = Guid.NewGuid();
        var placedAt = _timeProvider.GetUtcNow();

        var tracking = new OrderTrackingDto(
            OrderId: orderId,
            Status: "Preparing",
            TotalCost: totalCost,
            EstimatedTimeMinutes: estimatedMinutes,
            ChosenOven: ovenName,
            PlacedAt: placedAt,
            CompletedAt: null,
            PreparedPizzas: null
        );

        _orderTracker[orderId] = tracking;

        if (_orderRepository is not null)
        {
            await _orderRepository.SaveOrderAsync(tracking);
        }

        // Background baking with completion callback
        _ = Task.Run(async () =>
        {
            try
            {
                var pizzas = await selectedOven.PreparePizzas(prepareOrder, stock);
                var completedAt = _timeProvider.GetUtcNow();
                var updatedTracking = tracking with
                {
                    Status = "Ready",
                    CompletedAt = completedAt,
                    PreparedPizzas = pizzas.ToList()
                };

                _orderTracker[orderId] = updatedTracking;

                if (_orderRepository is not null)
                {
                    await _orderRepository.UpdateOrderAsync(updatedTracking);
                }

                Console.WriteLine($"[PIZZA PLACE] Order {orderId} is READY! Baked {pizzas.Count()} pizzas using {ovenName} at {completedAt:HH:mm:ss} UTC.");
            }
            catch (Exception ex)
            {
                var failedTracking = tracking with
                {
                    Status = "Failed",
                    ErrorMessage = ex.Message
                };

                _orderTracker[orderId] = failedTracking;

                if (_orderRepository is not null)
                {
                    await _orderRepository.UpdateOrderAsync(failedTracking);
                }

                Console.WriteLine($"[PIZZA PLACE] Order {orderId} FAILED during baking: {ex.Message}");
            }
        });

        return new OrderReceiptDto(
            OrderId: orderId,
            Status: "Preparing",
            TotalCost: totalCost,
            EstimatedTimeMinutes: estimatedMinutes,
            ChosenOven: ovenName,
            PlacedAt: placedAt
        );

        PizzaRecipeDto GetPizzaRecipe(PizzaRecipeType pizzaType, ComparableList<PizzaRecipeDto> recipeList) =>
            recipeList.FirstOrDefault(x => x.RecipeType == pizzaType) ??
            throw new PizzaException($"Missing recipe. Recipe service did not return a recipe for {pizzaType} which was expected.");
    }

    public OrderTrackingDto? GetOrderStatus(Guid orderId)
    {
        if (_orderTracker.TryGetValue(orderId, out var tracking))
            return tracking;

        if (_orderRepository is not null)
        {
            var fromDb = _orderRepository.GetOrderAsync(orderId).GetAwaiter().GetResult();
            if (fromDb is not null)
            {
                _orderTracker[orderId] = fromDb;
                return fromDb;
            }
        }

        return null;
    }

    public IEnumerable<OrderTrackingDto> GetAllOrders()
    {
        if (_orderRepository is not null)
        {
            var dbOrders = _orderRepository.GetAllOrdersAsync().GetAwaiter().GetResult().ToList();
            foreach (var order in dbOrders)
            {
                _orderTracker[order.OrderId] = order;
            }
            return dbOrders;
        }

        return _orderTracker.Values;
    }

    public async Task<IEnumerable<Pizza>> HandlePizzaOrder(PizzaOrder order)
    {
        var recipes = await _recipeService.GetPizzaRecipes(order);
        if (await _stockService.HasInsufficientStock(order, recipes))
            throw new PizzaException("Unable to take in order. Insufficient stock.");

        var stock = await _stockService.GetStock(order, recipes);

        var prepareOrder = order.RequestedOrder
            .GroupBy(x => x.PizzaType)
            .Select(x => new PizzaPrepareOrder(GetPizzaRecipe(x.Key, recipes), x.Aggregate(0, (total, request) => total + request.Amount)))
            .ToComparableList();

        var oven = _pizzaOven ?? (_smartOvenDispatcher?.SelectBestOven(prepareOrder).Oven) ?? throw new InvalidOperationException("No oven configured.");
        return await oven.PreparePizzas(prepareOrder, stock);

        PizzaRecipeDto GetPizzaRecipe(PizzaRecipeType pizzaType, ComparableList<PizzaRecipeDto> recipesList) =>
            recipesList.FirstOrDefault(x => x.RecipeType == pizzaType) ??
            throw new PizzaException($"Missing recipe. Recipe service did not return a recipe for {pizzaType} which was expected.");
    }

    private double CalculateTotalCost(PizzaOrder order)
    {
        if (_menuService is null)
            return order.RequestedOrder.Sum(x => x.Amount * 10.0);

        var currentMenu = _menuService.GetMenu(_timeProvider.GetUtcNow());
        double total = 0;

        foreach (var item in order.RequestedOrder)
        {
            var menuItem = currentMenu.Items.FirstOrDefault(x => x.PizzaType == item.PizzaType);
            var price = menuItem?.Price ?? 10.0;
            total += price * item.Amount;
        }

        return Math.Round(total, 2);
    }
}
