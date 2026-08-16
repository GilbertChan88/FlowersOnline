using FlowerShop.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace FlowerShop.Web.Controllers;

/// <summary>Aggregated store metrics for dashboards and reporting.</summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AnalyticsController : ControllerBase
{
    private readonly IAnalyticsService _analytics;
    public AnalyticsController(IAnalyticsService analytics) => _analytics = analytics;

    /// <summary>Returns headline KPIs, time series and breakdowns for the store.</summary>
    [HttpGet]
    public async Task<ActionResult<AnalyticsSummary>> Get([FromQuery] int revenueDays = 14)
    {
        if (revenueDays is < 1 or > 90) revenueDays = 14;
        return Ok(await _analytics.GetSummaryAsync(revenueDays));
    }
}
