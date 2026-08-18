using PizzaPlace.Models.Types;

namespace PizzaPlace.Models;

public record DrinkItemDto(string Title, DrinkType DrinkType, double Price, bool SoldOut = false);

public record SideItemDto(string Title, SideType SideType, double Price, bool SoldOut = false);

public record ComboMealDto(
    string Id,
    string Title,
    string Description,
    PizzaRecipeType PizzaType,
    DrinkType DrinkType,
    SideType SideType,
    double OriginalPrice,
    double ComboPrice,
    int DiscountPercent = 15,
    bool SoldOut = false
);

public record FullMenuDto(
    string MenuTitle,
    List<ComboMealDto> Combos,
    List<MenuItem> Pizzas,
    List<DrinkItemDto> Drinks,
    List<SideItemDto> Sides
);
