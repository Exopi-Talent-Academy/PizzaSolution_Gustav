using Microsoft.AspNetCore.Mvc;
using PizzaPlace.Repositories;
using PizzaPlace.Services;

namespace PizzaPlace.Controllers;

[Route("api/analytics")]
public class AnalyticsController(IAnalyticsService analyticsService, IOrderRepository? orderRepository = null) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAnalytics()
    {
        var report = await analyticsService.GetAnalyticsReportAsync();
        return Ok(report);
    }

    [HttpPost("reset")]
    public async Task<IActionResult> ResetOrdersAndRevenue()
    {
        if (orderRepository is not null)
        {
            await orderRepository.ClearOrdersAsync();
        }

        return Ok(new { success = true, message = "Orders and revenue tracking have been successfully reset." });
    }
}

