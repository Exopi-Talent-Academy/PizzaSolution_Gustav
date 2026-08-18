using Microsoft.AspNetCore.Mvc;
using PizzaPlace.Models;
using PizzaPlace.Services;

namespace PizzaPlace.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SimulationController(ISimulationService simulationService) : ControllerBase
{
    [HttpPost("run")]
    public async Task<ActionResult<SimulationResultDto>> RunSimulation([FromQuery] int days = 1)
    {
        if (days is not (1 or 3 or 7))
        {
            if (days <= 0) days = 1;
            if (days > 30) days = 30;
        }

        var result = await simulationService.SimulateDaysAsync(days);
        return Ok(result);
    }
}
