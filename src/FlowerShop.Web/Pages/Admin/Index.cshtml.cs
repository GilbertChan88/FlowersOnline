using FlowerShop.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FlowerShop.Web.Pages.Admin;

public class IndexModel : AdminPageModel
{
    private readonly IAnalyticsService _analytics;
    public IndexModel(IAnalyticsService analytics) => _analytics = analytics;

    public AnalyticsSummary Summary { get; private set; } = default!;

    public async Task OnGetAsync()
    {
        Summary = await _analytics.GetSummaryAsync(revenueDays: 14);
    }
}
