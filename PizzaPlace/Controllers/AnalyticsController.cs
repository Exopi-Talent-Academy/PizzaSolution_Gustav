using Microsoft.AspNetCore.Mvc;
using PizzaPlace.Services;

namespace PizzaPlace.Controllers;

[Route("api/analytics")]
public class AnalyticsController(IAnalyticsService analyticsService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAnalytics()
    {
        var report = await analyticsService.GetAnalyticsReportAsync();
        return Ok(report);
    }
}
