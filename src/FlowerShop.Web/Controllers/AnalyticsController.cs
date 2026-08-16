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

    /// <summary>
    /// Returns headline KPIs, time series and breakdowns for the store.
    /// Provide <paramref name="from"/>/<paramref name="to"/> (yyyy-MM-dd) to scope
    /// the report, or <paramref name="days"/> as a shortcut for the last N days.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<AnalyticsSummary>> Get(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int? days)
    {
        if (from is null && to is null && days is > 0)
        {
            to = DateTime.UtcNow.Date;
            from = to.Value.AddDays(-(days.Value - 1));
        }
        return Ok(await _analytics.GetSummaryAsync(from, to));
    }
}
