using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using PizzaPlace.Models;
using PizzaPlace.Models.Types;

namespace PizzaPlace.Repositories;

public class RecipeRepository : IRecipeRepository
{
    private readonly string _connectionString;
    private static readonly object _lock = new();
    private readonly ConcurrentDictionary<PizzaRecipeType, PizzaRecipeDto> _recipeCache = new();

    [ActivatorUtilitiesConstructor]
    public RecipeRepository(IConfiguration configuration) : this(configuration.GetConnectionString("DefaultConnection") ?? "Data Source=pizzaplace.db")
    {
    }

    public RecipeRepository(string connectionString = "Data Source=pizzaplace.db")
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
                CREATE TABLE IF NOT EXISTS Recipes (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    RecipeType TEXT UNIQUE NOT NULL,
                    CookingTimeMinutes INTEGER NOT NULL,
                    IngredientsJson TEXT NOT NULL
                );
                """;
            command.ExecuteNonQuery();
        }
    }

    public async Task<long> AddRecipe(PizzaRecipeDto recipe)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var checkCmd = connection.CreateCommand();
        checkCmd.CommandText = "SELECT COUNT(1) FROM Recipes WHERE RecipeType = @RecipeType;";
        checkCmd.Parameters.AddWithValue("@RecipeType", recipe.RecipeType.ToString());

        var count = (long)(await checkCmd.ExecuteScalarAsync())!;
        if (count > 0)
            throw new PizzaException($"Recipe already added for {recipe.RecipeType}.");

        var insertCmd = connection.CreateCommand();
        insertCmd.CommandText = """
            INSERT INTO Recipes (RecipeType, CookingTimeMinutes, IngredientsJson)
            VALUES (@RecipeType, @CookingTimeMinutes, @IngredientsJson);
            SELECT last_insert_rowid();
            """;
        insertCmd.Parameters.AddWithValue("@RecipeType", recipe.RecipeType.ToString());
        insertCmd.Parameters.AddWithValue("@CookingTimeMinutes", recipe.CookingTimeMinutes);
        insertCmd.Parameters.AddWithValue("@IngredientsJson", JsonSerializer.Serialize(recipe.Ingredients));

        var id = (long)(await insertCmd.ExecuteScalarAsync())!;
        _recipeCache[recipe.RecipeType] = recipe with { Id = id };
        return id;
    }

    public async Task<PizzaRecipeDto> GetRecipe(PizzaRecipeType recipeType)
    {
        if (_recipeCache.TryGetValue(recipeType, out var cached))
            return cached;

        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, CookingTimeMinutes, IngredientsJson FROM Recipes WHERE RecipeType = @RecipeType;";
        command.Parameters.AddWithValue("@RecipeType", recipeType.ToString());

        using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            throw new PizzaException($"Recipe does not exists of type {recipeType}.");

        var id = reader.GetInt64(0);
        var cookingTime = reader.GetInt32(1);
        var ingredientsJson = reader.GetString(2);
        var ingredients = JsonSerializer.Deserialize<ComparableList<StockDto>>(ingredientsJson) ?? [];

        var recipe = new PizzaRecipeDto(recipeType, ingredients, cookingTime, id);
        _recipeCache[recipeType] = recipe;
        return recipe;
    }

    public async Task UpdateRecipe(PizzaRecipeDto recipe)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var checkCmd = connection.CreateCommand();
        checkCmd.CommandText = "SELECT Id FROM Recipes WHERE RecipeType = @RecipeType;";
        checkCmd.Parameters.AddWithValue("@RecipeType", recipe.RecipeType.ToString());

        var idObj = await checkCmd.ExecuteScalarAsync();
        if (idObj is null)
            throw new PizzaException($"Recipe does not exists of type {recipe.RecipeType}.");

        var updateCmd = connection.CreateCommand();
        updateCmd.CommandText = """
            UPDATE Recipes 
            SET CookingTimeMinutes = @CookingTimeMinutes, IngredientsJson = @IngredientsJson 
            WHERE RecipeType = @RecipeType;
            """;
        updateCmd.Parameters.AddWithValue("@CookingTimeMinutes", recipe.CookingTimeMinutes);
        updateCmd.Parameters.AddWithValue("@IngredientsJson", JsonSerializer.Serialize(recipe.Ingredients));
        updateCmd.Parameters.AddWithValue("@RecipeType", recipe.RecipeType.ToString());

        await updateCmd.ExecuteNonQueryAsync();
        _recipeCache[recipe.RecipeType] = recipe;
    }

    public async Task AddStandardRecipes()
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        foreach (var recipe in GetStandardRecipes())
        {
            var checkCmd = connection.CreateCommand();
            checkCmd.CommandText = "SELECT COUNT(1) FROM Recipes WHERE RecipeType = @RecipeType;";
            checkCmd.Parameters.AddWithValue("@RecipeType", recipe.RecipeType.ToString());
            var count = (long)(await checkCmd.ExecuteScalarAsync())!;
            if (count == 0)
            {
                await AddRecipe(recipe);
            }
        }

        static List<PizzaRecipeDto> GetStandardRecipes() =>
        [
            new PizzaRecipeDto(PizzaRecipeType.StandardPizza, [
                new StockDto(StockType.Dough, 1),
                new StockDto(StockType.Tomatoes, 2),
                new StockDto(StockType.GratedCheese, 1),
                new StockDto(StockType.Oregano, 1)
            ], 10),
            new PizzaRecipeDto(PizzaRecipeType.MargheritaPizza, [
                new StockDto(StockType.Dough, 1),
                new StockDto(StockType.Tomatoes, 2),
                new StockDto(StockType.GratedCheese, 2),
                new StockDto(StockType.Basil, 1)
            ], 8),
            new PizzaRecipeDto(PizzaRecipeType.PepperoniPizza, [
                new StockDto(StockType.Dough, 1),
                new StockDto(StockType.Tomatoes, 2),
                new StockDto(StockType.GratedCheese, 1),
                new StockDto(StockType.Bacon, 2)
            ], 10),
            new PizzaRecipeDto(PizzaRecipeType.HawaiianPizza, [
                new StockDto(StockType.Dough, 1),
                new StockDto(StockType.Tomatoes, 2),
                new StockDto(StockType.GratedCheese, 1),
                new StockDto(StockType.Bacon, 1)
            ], 10),
            new PizzaRecipeDto(PizzaRecipeType.QuattroFormaggiPizza, [
                new StockDto(StockType.Dough, 1),
                new StockDto(StockType.GratedCheese, 2),
                new StockDto(StockType.UngratedCheese, 1),
                new StockDto(StockType.Oregano, 1)
            ], 9),
            new PizzaRecipeDto(PizzaRecipeType.VeggieDelightPizza, [
                new StockDto(StockType.Dough, 1),
                new StockDto(StockType.Tomatoes, 2),
                new StockDto(StockType.BellPeppers, 2),
                new StockDto(StockType.GratedCheese, 1),
                new StockDto(StockType.Basil, 1)
            ], 9),
            new PizzaRecipeDto(PizzaRecipeType.SpicyInfernoPizza, [
                new StockDto(StockType.Dough, 1),
                new StockDto(StockType.Tomatoes, 2),
                new StockDto(StockType.Bacon, 1),
                new StockDto(StockType.ChiliFlakes, 2)
            ], 10),
            new PizzaRecipeDto(PizzaRecipeType.HorseRadishPizza, [
                new StockDto(StockType.Dough, 1),
                new StockDto(StockType.Tomatoes, 2),
                new StockDto(StockType.BlackPepper, 1),
                new StockDto(StockType.Oregano, 1)
            ], 9),
            new PizzaRecipeDto(PizzaRecipeType.EmptyPizza, [
                new StockDto(StockType.Dough, 1)
            ], 5),
            new PizzaRecipeDto(PizzaRecipeType.ExtremelyTastyPizza, [
                new StockDto(StockType.FermentedDough, 1),
                new StockDto(StockType.Tomatoes, 2),
                new StockDto(StockType.GratedCheese, 1),
                new StockDto(StockType.Basil, 1),
                new StockDto(StockType.GarlicPowder, 1),
                new StockDto(StockType.Bacon, 1)
            ], 10),
            new PizzaRecipeDto(PizzaRecipeType.OddPizza, [
                new StockDto(StockType.FermentedDough, 1),
                new StockDto(StockType.Tomatoes, 1),
                new StockDto(StockType.GarlicPowder, 1),
                new StockDto(StockType.ChiliFlakes, 1)
            ], 10),
            new PizzaRecipeDto(PizzaRecipeType.RarePizza, [
                new StockDto(StockType.FermentedDough, 1),
                new StockDto(StockType.Tomatoes, 2),
                new StockDto(StockType.GratedCheese, 2),
                new StockDto(StockType.Basil, 2),
                new StockDto(StockType.GarlicPowder, 1),
                new StockDto(StockType.BlackPepper, 1)
            ], 15),
        ];
    }
}
