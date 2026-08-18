using PizzaPlace.Models.Types;

namespace PizzaPlace.Services;

public class MenuService : IMenuService
{
    public Menu GetMenu(DateTimeOffset menuDate)
    {
        var utcTime = menuDate.UtcDateTime.TimeOfDay;
        var isLunch = utcTime >= new TimeSpan(11, 0, 0) && utcTime < new TimeSpan(14, 0, 0);

        return isLunch ? CreateLunchMenu() : CreateStandardMenu();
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

 