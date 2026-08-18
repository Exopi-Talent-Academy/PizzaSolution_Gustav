using PizzaPlace.Models;
using PizzaPlace.Models.Types;
using PizzaPlace.Repositories;

namespace PizzaPlace.Services;

public class MenuService : IMenuService
{
    private readonly IStockRepository? _stockRepository;
    private readonly IRecipeRepository? _recipeRepository;

    public MenuService()
    {
    }

    public MenuService(IStockRepository stockRepository, IRecipeRepository recipeRepository)
    {
        _stockRepository = stockRepository;
        _recipeRepository = recipeRepository;
    }

    public Menu GetMenu(DateTimeOffset menuDate)
    {
        var utcTime = menuDate.UtcDateTime.TimeOfDay;
        var isLunch = utcTime >= new TimeSpan(11, 0, 0) && utcTime < new TimeSpan(14, 0, 0);

        return isLunch ? CreateLunchMenu() : CreateStandardMenu();
    }

    public async Task<FullMenuDto> GetFullMenuAsync(DateTimeOffset menuDate)
    {
        var baseMenu = GetMenu(menuDate);
        var updatedPizzas = new List<MenuItem>();

        // Dynamically evaluate SoldOut flags based on live repository stock
        foreach (var item in baseMenu.Items)
        {
            var isSoldOut = false;
            if (_recipeRepository is not null && _stockRepository is not null)
            {
                try
                {
                    var recipe = await _recipeRepository.GetRecipe(item.PizzaType);
                    foreach (var ingredient in recipe.Ingredients)
                    {
                        var stock = await _stockRepository.GetStock(ingredient.StockType);
                        if (stock.Amount < ingredient.Amount)
                        {
                            isSoldOut = true;
                            break;
                        }
                    }
                }
                catch
                {
                    isSoldOut = true;
                }
            }

            updatedPizzas.Add(item with { SoldOut = isSoldOut });
        }

        // Drinks list with live stock checks
        var drinks = new List<DrinkItemDto>
        {
            new("Classic Coca-Cola (330ml)", DrinkType.Cola, 3.50),
            new("Coca-Cola Zero Sugar (330ml)", DrinkType.ZeroCola, 3.50),
            new("Fresh Sparkling Lemonade", DrinkType.Lemonade, 4.00),
            new("San Pellegrino Sparkling Water", DrinkType.SparklingWater, 2.50),
            new("Artisanal Peach Iced Tea", DrinkType.IcedTea, 3.50),
        };

        var updatedDrinks = new List<DrinkItemDto>();
        foreach (var drink in drinks)
        {
            var isSoldOut = false;
            if (_stockRepository is not null)
            {
                var stock = await _stockRepository.GetStock(Enum.Parse<StockType>(drink.DrinkType.ToString()));
                if (stock.Amount <= 0)
                    isSoldOut = true;
            }
            updatedDrinks.Add(drink with { SoldOut = isSoldOut });
        }

        // Sides / Crispy Fries list with live stock checks
        var sides = new List<SideItemDto>
        {
            new("Golden Crispy Classic Fries", SideType.ClassicFries, 4.50),
            new("Seasoned Spiral Curly Fries", SideType.CurlyFries, 5.50),
            new("Toasted Herb Garlic Bread", SideType.GarlicBread, 5.00),
            new("Crispy Mozzarella Cheese Sticks", SideType.CheeseSticks, 6.00),
        };

        var updatedSides = new List<SideItemDto>();
        foreach (var side in sides)
        {
            var isSoldOut = false;
            if (_stockRepository is not null)
            {
                var stock = await _stockRepository.GetStock(Enum.Parse<StockType>(side.SideType.ToString()));
                if (stock.Amount <= 0)
                    isSoldOut = true;
            }
            updatedSides.Add(side with { SoldOut = isSoldOut });
        }

        // Pre-made Combo Suggestions (at the top of the menu card with 15% discount)
        var combos = GenerateCombos(updatedPizzas, updatedDrinks, updatedSides);

        return new FullMenuDto(
            MenuTitle: baseMenu.Title,
            Combos: combos,
            Pizzas: updatedPizzas,
            Drinks: updatedDrinks,
            Sides: updatedSides
        );
    }

    private static List<ComboMealDto> GenerateCombos(List<MenuItem> pizzas, List<DrinkItemDto> drinks, List<SideItemDto> sides)
    {
        var comboDefinitions = new (string Id, string Title, string Description, PizzaRecipeType Pizza, DrinkType Drink, SideType Side)[]
        {
            ("combo-1", "The Solo Express Combo", "Standard House Pizza + Classic Crispy Fries + Ice Cold Coca-Cola", PizzaRecipeType.StandardPizza, DrinkType.Cola, SideType.ClassicFries),
            ("combo-2", "The Gourmet Feast Combo", "Extremely Tasty Pizza + Seasoned Curly Fries + Fresh Lemonade", PizzaRecipeType.ExtremelyTastyPizza, DrinkType.Lemonade, SideType.CurlyFries),
            ("combo-3", "The Italian Classic Trio", "Classic Margherita Pizza + Toasted Garlic Bread + Sparkling Water", PizzaRecipeType.MargheritaPizza, DrinkType.SparklingWater, SideType.GarlicBread),
            ("combo-4", "The Meat Lover's Duo", "Traditional Pepperoni Pizza + Mozzarella Cheese Sticks + Coke Zero", PizzaRecipeType.PepperoniPizza, DrinkType.ZeroCola, SideType.CheeseSticks),
        };

        var list = new List<ComboMealDto>();

        foreach (var def in comboDefinitions)
        {
            var pizza = pizzas.FirstOrDefault(p => p.PizzaType == def.Pizza);
            var drink = drinks.FirstOrDefault(d => d.DrinkType == def.Drink);
            var side = sides.FirstOrDefault(s => s.SideType == def.Side);

            var pizzaPrice = pizza?.Price ?? 12.0;
            var drinkPrice = drink?.Price ?? 3.5;
            var sidePrice = side?.Price ?? 4.5;

            var originalPrice = Math.Round(pizzaPrice + drinkPrice + sidePrice, 2);
            var comboPrice = Math.Round(originalPrice * 0.85, 2); // 15% Combo Discount

            var isSoldOut = (pizza?.SoldOut ?? false) || (drink?.SoldOut ?? false) || (side?.SoldOut ?? false);

            list.Add(new ComboMealDto(
                Id: def.Id,
                Title: def.Title,
                Description: def.Description,
                PizzaType: def.Pizza,
                DrinkType: def.Drink,
                SideType: def.Side,
                OriginalPrice: originalPrice,
                ComboPrice: comboPrice,
                DiscountPercent: 15,
                SoldOut: isSoldOut
            ));
        }

        return list;
    }

    private static Menu CreateStandardMenu() =>
        new("Standard Menu",
        [
            new("Classic Margherita Pizza", PizzaRecipeType.MargheritaPizza, 12.0),
            new("Traditional Pepperoni Pizza", PizzaRecipeType.PepperoniPizza, 14.0),
            new("Standard House Pizza", PizzaRecipeType.StandardPizza, 10.0),
            new("Extremely Tasty Pizza", PizzaRecipeType.ExtremelyTastyPizza, 18.0),
            new("Sweet and Savory Hawaiian Pizza", PizzaRecipeType.HawaiianPizza, 15.0),
            new("Four Cheese Quattro Formaggi Pizza", PizzaRecipeType.QuattroFormaggiPizza, 16.0),
            new("Fresh Veggie Delight Pizza", PizzaRecipeType.VeggieDelightPizza, 13.0),
            new("Fiery Spicy Inferno Pizza", PizzaRecipeType.SpicyInfernoPizza, 15.5),
            new("Our Chef's Odd Special Pizza", PizzaRecipeType.OddPizza, 17.0),
            new("Rare Gourmet Pizza", PizzaRecipeType.RarePizza, 22.0),
            new("Zesty Horse Radish Pizza", PizzaRecipeType.HorseRadishPizza, 14.5),
            new("Minimalist Empty Pizza Crust", PizzaRecipeType.EmptyPizza, 6.0)
        ]);

    private static Menu CreateLunchMenu() =>
        new("Lunch Menu",
        [
            new("Classic Margherita Pizza (Lunch Special)", PizzaRecipeType.MargheritaPizza, 8.5),
            new("Traditional Pepperoni Pizza (Lunch Special)", PizzaRecipeType.PepperoniPizza, 9.5),
            new("Standard House Pizza (Lunch Special)", PizzaRecipeType.StandardPizza, 7.5),
            new("Extremely Tasty Pizza (Lunch Special)", PizzaRecipeType.ExtremelyTastyPizza, 12.5),
            new("Sweet and Savory Hawaiian Pizza (Lunch Special)", PizzaRecipeType.HawaiianPizza, 10.0),
            new("Four Cheese Quattro Formaggi Pizza (Lunch Special)", PizzaRecipeType.QuattroFormaggiPizza, 11.0),
            new("Fresh Veggie Delight Pizza (Lunch Special)", PizzaRecipeType.VeggieDelightPizza, 9.0),
            new("Fiery Spicy Inferno Pizza (Lunch Special)", PizzaRecipeType.SpicyInfernoPizza, 10.5),
            new("Our Chef's Odd Special Pizza (Lunch Special)", PizzaRecipeType.OddPizza, 11.5),
            new("Rare Gourmet Pizza (Lunch Special)", PizzaRecipeType.RarePizza, 15.0),
            new("Zesty Horse Radish Pizza (Lunch Special)", PizzaRecipeType.HorseRadishPizza, 10.0),
            new("Minimalist Empty Pizza Crust (Lunch Special)", PizzaRecipeType.EmptyPizza, 4.0)
        ]);
}