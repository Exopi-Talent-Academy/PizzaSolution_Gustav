using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using PizzaPlace.Models;
using PizzaPlace.Models.Types;
using PizzaPlace.Pizzas;

namespace PizzaPlace.Repositories;

public class OrderRepository : IOrderRepository
{
    private readonly string _connectionString;
    private static readonly object _lock = new();

    [ActivatorUtilitiesConstructor]
    public OrderRepository(IConfiguration configuration) 
        : this(configuration.GetConnectionString("DefaultConnection") ?? "Data Source=pizzaplace.db")
    {
    }

    public OrderRepository(string connectionString = "Data Source=pizzaplace.db")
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
                CREATE TABLE IF NOT EXISTS Orders (
                    OrderId TEXT PRIMARY KEY,
                    Status TEXT NOT NULL,
                    TotalCost REAL NOT NULL,
                    EstimatedTimeMinutes INTEGER NOT NULL,
                    ChosenOven TEXT NOT NULL,
                    PlacedAt TEXT NOT NULL,
                    CompletedAt TEXT,
                    PreparedPizzasJson TEXT,
                    ErrorMessage TEXT
                );
                """;
            command.ExecuteNonQuery();
        }
    }

    public async Task SaveOrderAsync(OrderTrackingDto order)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Orders (OrderId, Status, TotalCost, EstimatedTimeMinutes, ChosenOven, PlacedAt, CompletedAt, PreparedPizzasJson, ErrorMessage)
            VALUES (@OrderId, @Status, @TotalCost, @EstimatedTimeMinutes, @ChosenOven, @PlacedAt, @CompletedAt, @PreparedPizzasJson, @ErrorMessage);
            """;
        command.Parameters.AddWithValue("@OrderId", order.OrderId.ToString());
        command.Parameters.AddWithValue("@Status", order.Status);
        command.Parameters.AddWithValue("@TotalCost", order.TotalCost);
        command.Parameters.AddWithValue("@EstimatedTimeMinutes", order.EstimatedTimeMinutes);
        command.Parameters.AddWithValue("@ChosenOven", order.ChosenOven);
        command.Parameters.AddWithValue("@PlacedAt", order.PlacedAt.ToString("O"));
        command.Parameters.AddWithValue("@CompletedAt", order.CompletedAt?.ToString("O") ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("@PreparedPizzasJson", order.PreparedPizzas != null ? JsonSerializer.Serialize(order.PreparedPizzas.Select(p => p.Type)) : (object)DBNull.Value);
        command.Parameters.AddWithValue("@ErrorMessage", order.ErrorMessage ?? (object)DBNull.Value);

        await command.ExecuteNonQueryAsync();
    }

    public async Task UpdateOrderAsync(OrderTrackingDto order)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE Orders 
            SET Status = @Status, CompletedAt = @CompletedAt, PreparedPizzasJson = @PreparedPizzasJson, ErrorMessage = @ErrorMessage
            WHERE OrderId = @OrderId;
            """;
        command.Parameters.AddWithValue("@Status", order.Status);
        command.Parameters.AddWithValue("@CompletedAt", order.CompletedAt?.ToString("O") ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("@PreparedPizzasJson", order.PreparedPizzas != null ? JsonSerializer.Serialize(order.PreparedPizzas.Select(p => p.Type)) : (object)DBNull.Value);
        command.Parameters.AddWithValue("@ErrorMessage", order.ErrorMessage ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("@OrderId", order.OrderId.ToString());

        await command.ExecuteNonQueryAsync();
    }

    public async Task<OrderTrackingDto?> GetOrderAsync(Guid orderId)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = "SELECT OrderId, Status, TotalCost, EstimatedTimeMinutes, ChosenOven, PlacedAt, CompletedAt, PreparedPizzasJson, ErrorMessage FROM Orders WHERE OrderId = @OrderId;";
        command.Parameters.AddWithValue("@OrderId", orderId.ToString());

        using var reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return MapReaderToOrder(reader);
        }

        return null;
    }

    public async Task<IEnumerable<OrderTrackingDto>> GetAllOrdersAsync()
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = "SELECT OrderId, Status, TotalCost, EstimatedTimeMinutes, ChosenOven, PlacedAt, CompletedAt, PreparedPizzasJson, ErrorMessage FROM Orders ORDER BY PlacedAt DESC;";

        var list = new List<OrderTrackingDto>();
        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(MapReaderToOrder(reader));
        }

        return list;
    }

    public async Task ClearOrdersAsync()
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Orders;";
        await command.ExecuteNonQueryAsync();
    }

    private static OrderTrackingDto MapReaderToOrder(SqliteDataReader reader)
    {
        var orderId = Guid.Parse(reader.GetString(0));
        var status = reader.GetString(1);
        var totalCost = reader.GetDouble(2);
        var estMinutes = reader.GetInt32(3);
        var chosenOven = reader.GetString(4);
        var placedAt = DateTimeOffset.Parse(reader.GetString(5));
        DateTimeOffset? completedAt = !reader.IsDBNull(6) ? DateTimeOffset.Parse(reader.GetString(6)) : null;
        var pizzasJson = !reader.IsDBNull(7) ? reader.GetString(7) : null;
        var pizzas = DeserializePizzas(pizzasJson);
        var error = !reader.IsDBNull(8) ? reader.GetString(8) : null;

        return new OrderTrackingDto(orderId, status, totalCost, estMinutes, chosenOven, placedAt, completedAt, pizzas, error);
    }

    private static List<Pizza>? DeserializePizzas(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;

        try
        {
            var types = JsonSerializer.Deserialize<List<PizzaRecipeType>>(json);
            if (types == null) return null;

            return types.Select(t => t == PizzaRecipeType.ExtremelyTastyPizza
                ? (Pizza)new ExtremelyTastyPizza()
                : new StandardPizza()).ToList();
        }
        catch
        {
            return null;
        }
    }
}
