using PizzaPlace.Models.Types;

namespace PizzaPlace.Models;

public record DrinkAmountDto(DrinkType DrinkType, int Amount);

public record SideAmountDto(SideType SideType, int Amount);

public record ComboOrderDto(string ComboId, PizzaRecipeType PizzaType, DrinkType DrinkType, SideType SideType, int Amount);

public record CartOrderRequest(
    List<PizzaAmount>? Pizzas,
    List<DrinkAmountDto>? Drinks,
    List<SideAmountDto>? Sides,
    List<ComboOrderDto>? Combos
);
