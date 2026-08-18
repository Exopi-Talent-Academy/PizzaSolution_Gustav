using System.Text.Json.Serialization;

namespace PizzaPlace.Models.Types;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum SideType
{
    ClassicFries,
    CurlyFries,
    GarlicBread,
    CheeseSticks,
}
