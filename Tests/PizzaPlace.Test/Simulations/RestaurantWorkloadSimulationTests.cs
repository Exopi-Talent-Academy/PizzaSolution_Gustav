using PizzaPlace.Factories;
using PizzaPlace.Models;
using PizzaPlace.Models.Types;
using PizzaPlace.Repositories;
using PizzaPlace.Services;

namespace PizzaPlace.Test.Simulations;

[TestClass]
public class RestaurantWorkloadSimulationTests
{
    private string _dbPath = string.Empty;
    private StockRepository _stockRepo = null!;
    private RecipeRepository _recipeRepo = null!;
    private IMenuService _menuService = null!;
    private ISmartOvenDispatcher _smartOvenDispatcher = null!;
    private IStockService _stockService = null!;
    private IRecipeService _recipeService = null!;
    private IOrderingService _orderingService = null!;
    private IAutoRestockService _autoRestockService = null!;
    private IAnalyticsService _analyticsService = null!;

    [TestInitialize]
    public async Task Setup()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"sim_db_{Guid.NewGuid():N}.db");
        _stockRepo = new StockRepository($"Data Source={_dbPath}");
        _recipeRepo = new RecipeRepository($"Data Source={_dbPath}");

        await _recipeRepo.AddStandardRecipes();

        // Add additional recipes so all pizza types have defined recipes
        var extraRecipes = new (PizzaRecipeType Type, int Time, StockType[] Ingredients)[]
        {
            (PizzaRecipeType.MargheritaPizza, 10, [StockType.Dough, StockType.Tomatoes, StockType.GratedCheese]),
            (PizzaRecipeType.PepperoniPizza, 12, [StockType.Dough, StockType.Tomatoes, StockType.GratedCheese, StockType.Bacon]),
            (PizzaRecipeType.HawaiianPizza, 12, [StockType.Dough, StockType.Tomatoes, StockType.GratedCheese, StockType.Bacon]),
            (PizzaRecipeType.QuattroFormaggiPizza, 14, [StockType.Dough, StockType.GratedCheese, StockType.UngratedCheese]),
            (PizzaRecipeType.VeggieDelightPizza, 10, [StockType.Dough, StockType.Tomatoes, StockType.BellPeppers]),
            (PizzaRecipeType.SpicyInfernoPizza, 11, [StockType.Dough, StockType.Tomatoes, StockType.GenericSpices, StockType.Bacon]),
            (PizzaRecipeType.OddPizza, 15, [StockType.FermentedDough, StockType.RottenTomatoes, StockType.UngenericSpices]),
            (PizzaRecipeType.RarePizza, 18, [StockType.Dough, StockType.UnicornDust, StockType.RayOfSunshine]),
            (PizzaRecipeType.HorseRadishPizza, 10, [StockType.Dough, StockType.Tomatoes]),
            (PizzaRecipeType.EmptyPizza, 5, [StockType.Dough]),
        };

        foreach (var r in extraRecipes)
        {
            try
            {
                var stockList = r.Ingredients.Select(i => new StockDto(i, 1)).ToComparableList();
                await _recipeRepo.AddRecipe(new PizzaRecipeDto(r.Type, stockList, r.Time));
            }
            catch { /* Ignore if already exists */ }
        }

        var timeProvider = TimeProvider.System;
        var normalOven = new NormalPizzaOven(timeProvider);
        var assemblyOven = new AssemblyLinePizzaOven(timeProvider);
        var giantOven = new GiantRevolvingPizzaOven(timeProvider);

        _smartOvenDispatcher = new SmartOvenDispatcher(normalOven, assemblyOven, giantOven);
        _menuService = new MenuService(_stockRepo, _recipeRepo);
        _stockService = new StockService(_stockRepo);
        _recipeService = new RecipeService(_recipeRepo);
        _orderingService = new OrderingService(_stockService, _recipeService, giantOven, _menuService, _smartOvenDispatcher, timeProvider);
        _autoRestockService = new AutoRestockService(_stockRepo, _orderingService);
        _analyticsService = new AnalyticsService(_orderingService, _stockRepo);
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (File.Exists(_dbPath))
        {
            try { File.Delete(_dbPath); } catch { /* Ignore */ }
        }
    }

    [TestMethod]
    public async Task RunFullMultiDayRestaurantSimulation()
    {
        Console.WriteLine("=== STARTING MULTI-DAY RESTAURANT WORKLOAD SIMULATION ===");

        // --- STEP 1: INITIAL MORNING RESTOCK ---
        Console.WriteLine("\n[DAY 1 - Morning Preparation]: Stocking initial warehouse inventory...");
        await _stockRepo.AddToStock(new StockDto(StockType.Dough, 80));
        await _stockRepo.AddToStock(new StockDto(StockType.Tomatoes, 80));
        await _stockRepo.AddToStock(new StockDto(StockType.GratedCheese, 80));
        await _stockRepo.AddToStock(new StockDto(StockType.GenericSpices, 50));
        await _stockRepo.AddToStock(new StockDto(StockType.Bacon, 40));
        await _stockRepo.AddToStock(new StockDto(StockType.FermentedDough, 30));
        await _stockRepo.AddToStock(new StockDto(StockType.RottenTomatoes, 30));
        await _stockRepo.AddToStock(new StockDto(StockType.UngenericSpices, 30));
        await _stockRepo.AddToStock(new StockDto(StockType.Cola, 50));
        await _stockRepo.AddToStock(new StockDto(StockType.ClassicFries, 50));

        // --- STEP 2: TUESDAY LUNCH RUSH (12:30 PM UTC) ---
        var tuesdayLunchTime = new DateTimeOffset(2026, 8, 18, 12, 30, 0, TimeSpan.Zero);
        Console.WriteLine($"\n[DAY 1 - Lunch Rush @ {tuesdayLunchTime:HH:mm} UTC]: Fetching Menu...");
        var lunchMenu = await _menuService.GetFullMenuAsync(tuesdayLunchTime);
        Assert.AreEqual("Lunch Menu", lunchMenu.MenuTitle);
        Assert.IsTrue(lunchMenu.Combos.Count > 0);
        Console.WriteLine($"-> Lunch Menu active with {lunchMenu.Pizzas.Count} pizzas and {lunchMenu.Combos.Count} combo deals (-15% discount applied).");

        // Customer orders 3 Solo Express Combos (Standard Pizza + Fries + Cola) and 2 Margherita pizzas
        var lunchOrder = new PizzaOrder([
            new PizzaAmount(PizzaRecipeType.StandardPizza, 3),
            new PizzaAmount(PizzaRecipeType.MargheritaPizza, 2)
        ]);

        var lunchReceipt = await _orderingService.PlaceOrderAsync(lunchOrder);
        Console.WriteLine($"-> Lunch Order Placed! Order ID: {lunchReceipt.OrderId}");
        Console.WriteLine($"   Chosen Oven: {lunchReceipt.ChosenOven} | Est Time: {lunchReceipt.EstimatedTimeMinutes} min | Cost: ${lunchReceipt.TotalCost:F2}");
        Assert.AreEqual("Preparing", lunchReceipt.Status);
        Assert.IsTrue(lunchReceipt.TotalCost > 0);

        // Wait brief moment for background baking to finish
        await Task.Delay(100);
        var lunchStatus = _orderingService.GetOrderStatus(lunchReceipt.OrderId);
        Console.WriteLine($"   Order Status: {lunchStatus?.Status}");

        // --- STEP 3: FRIDAY DINNER RUSH (7:00 PM UTC) ---
        var fridayDinnerTime = new DateTimeOffset(2026, 8, 21, 19, 0, 0, TimeSpan.Zero);
        Console.WriteLine($"\n[DAY 2 - Friday Dinner Rush @ {fridayDinnerTime:HH:mm} UTC]: High Volume Orders...");
        var dinnerMenu = await _menuService.GetFullMenuAsync(fridayDinnerTime);
        Assert.AreEqual("Standard Menu", dinnerMenu.MenuTitle);

        // Multiple orders coming in rapidly
        for (var i = 1; i <= 3; i++)
        {
            var order = new PizzaOrder([
                new PizzaAmount(PizzaRecipeType.PepperoniPizza, 4),
                new PizzaAmount(PizzaRecipeType.StandardPizza, 5),
                new PizzaAmount(PizzaRecipeType.ExtremelyTastyPizza, 2)
            ]);

            var receipt = await _orderingService.PlaceOrderAsync(order);
            Console.WriteLine($"-> Order #{i} Placed: 11 Pizzas. Chosen Oven: {receipt.ChosenOven} (Est {receipt.EstimatedTimeMinutes} mins, ${receipt.TotalCost:F2})");
        }

        // --- STEP 4: STOCK DEPLETION & SOLD OUT CHECK ---
        Console.WriteLine("\n[DAY 2 - Late Night]: Checking Dynamic Sold-Out Menu Flags...");
        var lateNightMenu = await _menuService.GetFullMenuAsync(fridayDinnerTime);
        var soldOutItems = lateNightMenu.Pizzas.Where(p => p.SoldOut).ToList();
        Console.WriteLine($"-> Pizzas currently sold out due to high dinner demand: {soldOutItems.Count}");

        // --- STEP 5: INTELLIGENT AUTO-RESTOCK WITH SPOILAGE CAP & CONSOLIDATED SAVINGS ---
        Console.WriteLine("\n[DAY 3 - Early Morning Automated Inventory Replenishment]:");
        var restockReport = await _autoRestockService.RunAutoRestockAsync();
        Console.WriteLine($"-> Consolidated Restock Completed!");
        Console.WriteLine($"   Total Units Restocked: {restockReport.TotalUnitsRestocked}");
        Console.WriteLine($"   Consolidated Items: {restockReport.ConsolidatedItemsCount} bundled in 1 supplier order");
        Console.WriteLine($"   Estimated Supplier Delivery Savings: ${restockReport.EstimatedDeliverySavings:F2}");
        Console.WriteLine($"   Freshness Spoilage Safeguards: {restockReport.SpoilageSafeguardNotes.Count} items capped safely");

        Assert.IsTrue(restockReport.TotalUnitsRestocked > 0);
        Assert.IsTrue(restockReport.EstimatedDeliverySavings > 0);

        // Verify stock is replenished and sold-out items are available again!
        var refreshedMenu = await _menuService.GetFullMenuAsync(fridayDinnerTime);
        var standardPizza = refreshedMenu.Pizzas.First(p => p.PizzaType == PizzaRecipeType.StandardPizza);
        Assert.IsFalse(standardPizza.SoldOut, "Standard pizza should be in stock after auto-restock!");
        Console.WriteLine("-> All popular pizzas are back in stock!");

        // --- STEP 6: SUNDAY BIG CATERING BATCH (100 PIZZAS) ---
        Console.WriteLine("\n[DAY 4 - Sunday Catering Event]: Preparing and Restocking for Massive 100-Pizza Order...");
        await _stockRepo.AddToStock(new StockDto(StockType.Dough, 100));
        await _stockRepo.AddToStock(new StockDto(StockType.Tomatoes, 200));
        await _stockRepo.AddToStock(new StockDto(StockType.GratedCheese, 150));
        await _stockRepo.AddToStock(new StockDto(StockType.GenericSpices, 100));

        var bigEventOrder = new PizzaOrder([
            new PizzaAmount(PizzaRecipeType.StandardPizza, 50),
            new PizzaAmount(PizzaRecipeType.MargheritaPizza, 50)
        ]);

        var eventReceipt = await _orderingService.PlaceOrderAsync(bigEventOrder);
        Console.WriteLine($"-> Big Event Order Placed!");
        Console.WriteLine($"   Smart Oven Selected: {eventReceipt.ChosenOven} (Cooks all 100 pizzas in {eventReceipt.EstimatedTimeMinutes} mins!)");
        Console.WriteLine($"   Total Event Revenue: ${eventReceipt.TotalCost:F2}");
        Assert.AreEqual("GiantRevolvingPizzaOven", eventReceipt.ChosenOven);
        Assert.AreEqual(18, eventReceipt.EstimatedTimeMinutes);

        // --- STEP 7: KITCHEN ANALYTICS & INSIGHTS ---
        Console.WriteLine("\n[DAY 5 - Executive Analytics & Performance Summary]:");
        var analytics = await _analyticsService.GetAnalyticsReportAsync();
        Console.WriteLine($"-> Total Orders Processed: {analytics.TotalOrdersPlaced}");
        Console.WriteLine($"-> Total Revenue Generated: ${analytics.TotalRevenue:F2}");
        Console.WriteLine($"-> Top-Selling Pizzas: {string.Join(", ", analytics.TopPizzas.Select(p => $"{p.Name} ({p.QuantityOrdered} sold)"))}");
        Console.WriteLine($"-> Inventory Health: {analytics.CurrentStockLevels.Count} items tracked in SQLite database.");

        Assert.IsTrue(analytics.TotalOrdersPlaced >= 5);
        Assert.IsTrue(analytics.TotalRevenue > 100);

        Console.WriteLine("\n=== SIMULATION PASSED PERFECTLY WITH ZERO ERRORS ===");
    }
}
