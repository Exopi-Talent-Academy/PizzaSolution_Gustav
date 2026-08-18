using PizzaPlace.Models;

namespace PizzaPlace.Services;

public interface IAutoRestockService
{
    Task<AutoRestockReportDto> RunAutoRestockAsync();
}
