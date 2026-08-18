namespace PizzaPlace.Models.Types;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StockType
{
    // Dough & Cheeses
    Dough,
    FermentedDough,
    GratedCheese,
    UngratedCheese,

    // Produce & Meats
    Tomatoes,
    Bacon,
    BellPeppers,
    Anchovies,

    // Separated Individual Spices
    Oregano,
    Basil,
    ChiliFlakes,
    GarlicPowder,
    BlackPepper,

    // Beverages
    Cola,
    ZeroCola,
    Lemonade,
    SparklingWater,
    IcedTea,

    // Fries & Sides
    ClassicFries,
    CurlyFries,
    GarlicBread,
    CheeseSticks,

    // Legacy compatibility for test fixtures
    GenericSpices,
    RottenTomatoes,
    UngenericSpices,
    UnicornDust,
    RayOfSunshine,
    Sulphur,
    Chocolate,
    DoubleBacon,
    TrippleBacon,
}
