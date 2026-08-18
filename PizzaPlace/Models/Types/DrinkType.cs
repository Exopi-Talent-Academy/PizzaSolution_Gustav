using System.Text.Json.Serialization;

namespace PizzaPlace.Models.Types;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum DrinkType
{
    Cola,
    ZeroCola,
    Lemonade,
    SparklingWater,
    IcedTea,
}
