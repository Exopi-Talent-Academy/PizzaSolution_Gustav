using PizzaPlace.Models;

namespace PizzaPlace.Services;

public interface IMenuService
{
    Menu GetMenu(DateTimeOffset menuDate);
    Task<FullMenuDto> GetFullMenuAsync(DateTimeOffset menuDate);
}
