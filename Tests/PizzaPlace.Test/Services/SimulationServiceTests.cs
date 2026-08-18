using PizzaPlace.Factories;
using PizzaPlace.Models;
using PizzaPlace.Models.Types;
using PizzaPlace.Repositories;
using PizzaPlace.Services;

namespace PizzaPlace.Test.Services;

[TestClass]
public class SimulationServiceTests
{
    private string _dbPath = string.Empty;
    private StockRepository _stockRepo = null!;
    private RecipeRepository _recipeRepo = null!;
    private OrderRepository _orderRepo = null!;
    private StockService _stockService = null!;
    private RecipeService _recipeService = null!;
    private MenuService _menuService = null!;
    private SmartOvenDispatcher _dispatcher = null!;
    private OrderingService _orderingService = null!;
    private AutoRestockService _autoRestockService = null!;
    private SimulationService _simulationService = null!;

    [TestInitialize]
    public async Task Setup()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"sim_test_{Guid.NewGuid():N}.db");
        var conn = $"Data Source={_dbPath}";

        _stockRepo = new StockRepository(conn);
        _recipeRepo = new RecipeRepository(conn);
        _orderRepo = new OrderRepository(conn);

        await _stockRepo.AddStandardStocks();
        await _recipeRepo.AddStandardRecipes();

        _stockService = new StockService(_stockRepo);
        _recipeService = new RecipeService(_recipeRepo);
        _menuService = new MenuService(_stockRepo, _recipeRepo);
        _dispatcher = new SmartOvenDispatcher(new NormalPizzaOven(TimeProvider.System), new AssemblyLinePizzaOven(TimeProvider.System), new GiantRevolvingPizzaOven(TimeProvider.System));

        _orderingService = new OrderingService(
            _stockService,
            _recipeService,
            _menuService,
            _dispatcher,
            _orderRepo,
            TimeProvider.System
        );

        _autoRestockService = new AutoRestockService(_stockRepo, _orderingService);
        _simulationService = new SimulationService(_orderingService, _stockRepo, _autoRestockService, _orderRepo);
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
    [DataRow(1)]
    [DataRow(3)]
    [DataRow(7)]
    public async Task SimulateDaysAsync_GeneratesRealisticOrdersAndRevenue(int days)
    {
        // Act
        var result = await _simulationService.SimulateDaysAsync(days);

        // Assert
        Assert.AreEqual(days, result.DaysSimulated);
        Assert.IsTrue(result.TotalOrdersCreated >= days * 5, "Expected at least 5 orders per simulated day.");
        Assert.IsTrue(result.TotalPizzasBaked >= result.TotalOrdersCreated, "Pizzas count should be >= orders count.");
        Assert.IsTrue(result.TotalRevenueGenerated > 0, "Revenue should be positive.");
        Assert.AreEqual(days, result.DayLogs.Count, "Should produce 1 log line per simulated day.");
    }
}
