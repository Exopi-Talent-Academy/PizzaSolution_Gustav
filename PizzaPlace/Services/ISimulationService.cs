using PizzaPlace.Models;

namespace PizzaPlace.Services;

public interface ISimulationService
{
    Task<SimulationResultDto> SimulateDaysAsync(int days);
}
