using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using PizzaPlace.Models;
using PizzaPlace.Models.Types;

namespace PizzaPlace.Repositories;

public class StockRepository : IStockRepository
{
    private readonly string _connectionString;
    private static readonly object _lock = new();

    [ActivatorUtilitiesConstructor]
    public StockRepository(IConfiguration configuration) : this(configuration.GetConnectionString("DefaultConnection") ?? "Data Source=pizzaplace.db")
    {
    }

    public StockRepository(string connectionString = "Data Source=pizzaplace.db")
    {
        _connectionString = connectionString;
        InitializeDatabase();
    }

    private void InitializeDatabase()
    {
        lock (_lock)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = """
                PRAGMA journal_mode = WAL;
                PRAGMA synchronous = NORMAL;
                CREATE TABLE IF NOT EXISTS Stocks (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    StockType TEXT UNIQUE NOT NULL,
                    Amount INTEGER NOT NULL
                );
                """;
            command.ExecuteNonQuery();
        }
    }

    public async Task<StockDto> AddToStock(StockDto stock)
    {
        if (stock.Amount < 0)
            throw new PizzaException("Stock cannot have negative amount.");

        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        using var transaction = connection.BeginTransaction();
        try
        {
            var selectCmd = connection.CreateCommand();
            selectCmd.Transaction = transaction;
            selectCmd.CommandText = "SELECT Id, Amount FROM Stocks WHERE StockType = @StockType;";
            selectCmd.Parameters.AddWithValue("@StockType", stock.StockType.ToString());

            long id;
            int newAmount;

            using (var reader = await selectCmd.ExecuteReaderAsync())
            {
                if (await reader.ReadAsync())
                {
                    id = reader.GetInt64(0);
                    var currentAmount = reader.GetInt32(1);
                    newAmount = currentAmount + stock.Amount;

                    var updateCmd = connection.CreateCommand();
                    updateCmd.Transaction = transaction;
                    updateCmd.CommandText = "UPDATE Stocks SET Amount = @Amount WHERE Id = @Id;";
                    updateCmd.Parameters.AddWithValue("@Amount", newAmount);
                    updateCmd.Parameters.AddWithValue("@Id", id);
                    await updateCmd.ExecuteNonQueryAsync();
                }
                else
                {
                    newAmount = stock.Amount;
                    var insertCmd = connection.CreateCommand();
                    insertCmd.Transaction = transaction;
                    insertCmd.CommandText = "INSERT INTO Stocks (StockType, Amount) VALUES (@StockType, @Amount); SELECT last_insert_rowid();";
                    insertCmd.Parameters.AddWithValue("@StockType", stock.StockType.ToString());
                    insertCmd.Parameters.AddWithValue("@Amount", newAmount);
                    id = (long)(await insertCmd.ExecuteScalarAsync())!;
                }
            }

            transaction.Commit();
            return stock with { Id = id, Amount = newAmount };
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<StockDto> GetStock(StockType stockType)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Amount FROM Stocks WHERE StockType = @StockType;";
        command.Parameters.AddWithValue("@StockType", stockType.ToString());

        using var reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            var id = reader.GetInt64(0);
            var amount = reader.GetInt32(1);
            return new StockDto(stockType, amount, id);
        }

        return new StockDto(stockType, 0);
    }

    public async Task<Dictionary<StockType, int>> GetAllStock()
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = "SELECT StockType, Amount FROM Stocks;";

        var result = new Dictionary<StockType, int>();
        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            if (Enum.TryParse<StockType>(reader.GetString(0), out var stockType))
            {
                result[stockType] = reader.GetInt32(1);
            }
        }

        return result;
    }

    public async Task<StockDto> TakeStock(StockType stockType, int amount)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Unable to take zero or negative amount.");

        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        using var transaction = connection.BeginTransaction();
        try
        {
            var selectCmd = connection.CreateCommand();
            selectCmd.Transaction = transaction;
            selectCmd.CommandText = "SELECT Id, Amount FROM Stocks WHERE StockType = @StockType;";
            selectCmd.Parameters.AddWithValue("@StockType", stockType.ToString());

            long id;
            int currentAmount;

            using (var reader = await selectCmd.ExecuteReaderAsync())
            {
                if (!await reader.ReadAsync())
                    throw new PizzaException("Not enough stock to take the given amount.");

                id = reader.GetInt64(0);
                currentAmount = reader.GetInt32(1);
            }

            if (currentAmount < amount)
                throw new PizzaException("Not enough stock to take the given amount.");

            var updateCmd = connection.CreateCommand();
            updateCmd.Transaction = transaction;
            updateCmd.CommandText = "UPDATE Stocks SET Amount = @Amount WHERE Id = @Id;";
            updateCmd.Parameters.AddWithValue("@Amount", currentAmount - amount);
            updateCmd.Parameters.AddWithValue("@Id", id);
            await updateCmd.ExecuteNonQueryAsync();

            transaction.Commit();
            return new StockDto(stockType, amount, 0);
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<ComparableList<StockDto>> TakeStockBatch(IEnumerable<StockDto> items)
    {
        var itemList = items.ToList();
        if (itemList.Count == 0)
            return [];

        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        using var transaction = connection.BeginTransaction();
        try
        {
            var result = new ComparableList<StockDto>();

            foreach (var item in itemList)
            {
                if (item.Amount <= 0) continue;

                var selectCmd = connection.CreateCommand();
                selectCmd.Transaction = transaction;
                selectCmd.CommandText = "SELECT Id, Amount FROM Stocks WHERE StockType = @StockType;";
                selectCmd.Parameters.AddWithValue("@StockType", item.StockType.ToString());

                long id;
                int currentAmount;

                using (var reader = await selectCmd.ExecuteReaderAsync())
                {
                    if (!await reader.ReadAsync())
                        throw new PizzaException($"Not enough stock for {item.StockType}.");

                    id = reader.GetInt64(0);
                    currentAmount = reader.GetInt32(1);
                }

                if (currentAmount < item.Amount)
                    throw new PizzaException($"Not enough stock for {item.StockType}. Available: {currentAmount}, requested: {item.Amount}.");

                var updateCmd = connection.CreateCommand();
                updateCmd.Transaction = transaction;
                updateCmd.CommandText = "UPDATE Stocks SET Amount = @Amount WHERE Id = @Id;";
                updateCmd.Parameters.AddWithValue("@Amount", currentAmount - item.Amount);
                updateCmd.Parameters.AddWithValue("@Id", id);
                await updateCmd.ExecuteNonQueryAsync();

                result.Add(new StockDto(item.StockType, item.Amount, 0));
            }

            transaction.Commit();
            return result;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task AddStandardStocks()
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var countCmd = connection.CreateCommand();
        countCmd.CommandText = "SELECT COUNT(1) FROM Stocks;";
        var count = (long)(await countCmd.ExecuteScalarAsync())!;
        if (count > 0)
            return;

        var defaultStocks = new List<StockDto>
        {
            // Fresh & Core Ingredients
            new(StockType.Dough, 60),
            new(StockType.Tomatoes, 80),
            new(StockType.GratedCheese, 60),
            new(StockType.GenericSpices, 50),
            new(StockType.Bacon, 40),
            new(StockType.DoubleBacon, 30),
            new(StockType.BellPeppers, 25),
            new(StockType.Anchovies, 15),
            new(StockType.FermentedDough, 20),
            new(StockType.UngratedCheese, 15),
            
            // Beverages
            new(StockType.Cola, 30),
            new(StockType.ZeroCola, 30),
            new(StockType.Lemonade, 25),
            new(StockType.SparklingWater, 20),
            new(StockType.IcedTea, 0), // Intentionally 0 to demonstrate live Sold Out status

            // Fries & Warm Sides
            new(StockType.ClassicFries, 25),
            new(StockType.CurlyFries, 20),
            new(StockType.GarlicBread, 20),
            new(StockType.CheeseSticks, 0), // Intentionally 0 to demonstrate live Sold Out status

            // Specialty / Exotic items
            new(StockType.RottenTomatoes, 0), // Out of stock
            new(StockType.UngenericSpices, 0), // Out of stock
            new(StockType.UnicornDust, 0),
            new(StockType.RayOfSunshine, 0),
            new(StockType.Chocolate, 10),
            new(StockType.Sulphur, 0)
        };

        foreach (var item in defaultStocks)
        {
            await AddToStock(item);
        }
    }
}
