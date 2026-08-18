using Microsoft.AspNetCore.Mvc;
using PizzaPlace.Models;
using PizzaPlace.Repositories;
using PizzaPlace.Services;

namespace PizzaPlace.Controllers;

[Route("api/restocking")]
public class RestockingController(
    IStockRepository stockRepository,
    IAutoRestockService autoRestockService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Restock([FromBody] ComparableList<StockDto> stock)
    {
        var result = new ComparableList<StockDto>();
        foreach (var item in stock)
        {
            var updated = await stockRepository.AddToStock(item);
            result.Add(updated);
        }

        return Ok(result);
    }

    [HttpPost("auto")]
    public async Task<IActionResult> AutoRestock()
    {
        var report = await autoRestockService.RunAutoRestockAsync();
        return Ok(report);
    }
}
