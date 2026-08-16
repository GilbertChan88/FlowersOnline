using System.ComponentModel.DataAnnotations;
using FlowerShop.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FlowerShop.Web.Pages.Admin;

public class IndexModel : AdminPageModel
{
    private readonly IAnalyticsService _analytics;
    public IndexModel(IAnalyticsService analytics) => _analytics = analytics;

    public AnalyticsSummary Summary { get; private set; } = default!;

    [BindProperty(SupportsGet = true), DataType(DataType.Date)]
    public DateTime? From { get; set; }

    [BindProperty(SupportsGet = true), DataType(DataType.Date)]
    public DateTime? To { get; set; }

    public async Task OnGetAsync()
    {
        // Default to the last 30 days when no explicit range is supplied.
        Summary = await _analytics.GetSummaryAsync(From, To);

        // Reflect the effective range back into the inputs.
        From = Summary.FromDate;
        To = Summary.ToDate;
    }
}
