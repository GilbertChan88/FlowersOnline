using FlowerShop.Web.Data;
using FlowerShop.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Web.Services;

// ---- Analytics contracts ----
public record TimePoint(string Label, decimal Value);
public record NamedValue(string Name, decimal Value);
public record TopProduct(int ProductId, string Name, string? ImageUrl, int QuantitySold, decimal Revenue);
public record RecentOrder(string OrderNumber, string CustomerName, decimal Total, string Status, DateTime CreatedAt);

/// <summary>Aggregated metrics used by the admin dashboard and the analytics API.</summary>
public record AnalyticsSummary(
    DateTime FromDate,
    DateTime ToDate,
    decimal TotalRevenue,
    int TotalOrders,
    decimal AverageOrderValue,
    int TotalProducts,
    int TotalCustomers,
    int PendingOrders,
    int LowStockCount,
    int UnitsSold,
    IReadOnlyList<TimePoint> RevenueByDay,
    IReadOnlyList<NamedValue> OrdersByStatus,
    IReadOnlyList<TopProduct> TopProducts,
    IReadOnlyList<NamedValue> RevenueByCategory,
    IReadOnlyList<RecentOrder> RecentOrders);

public interface IAnalyticsService
{
    /// <summary>
    /// Builds an analytics summary for orders created within the inclusive
    /// date range. When either bound is null it defaults to the last 30 days.
    /// </summary>
    Task<AnalyticsSummary> GetSummaryAsync(DateTime? fromUtc = null, DateTime? toUtc = null);
}

public class AnalyticsService : IAnalyticsService
{
    private const decimal LowStockThreshold = 20;
    private readonly AppDbContext _db;

    public AnalyticsService(AppDbContext db) => _db = db;

    public async Task<AnalyticsSummary> GetSummaryAsync(DateTime? fromUtc = null, DateTime? toUtc = null)
    {
        // Normalise the range to whole days (inclusive). Default: last 30 days.
        var to = (toUtc?.Date ?? DateTime.UtcNow.Date);
        var from = (fromUtc?.Date ?? to.AddDays(-29));
        if (from > to) (from, to) = (to, from);

        // Upper bound is exclusive end-of-day so the whole "to" day is included.
        var toExclusive = to.AddDays(1);

        var allOrders = await _db.Orders
            .Include(o => o.Items)
            .AsNoTracking()
            .ToListAsync();

        // Orders created within the selected window.
        var windowOrders = allOrders
            .Where(o => o.CreatedAt >= from && o.CreatedAt < toExclusive)
            .ToList();

        // Revenue is recognised for every non-cancelled order in the window.
        var paidOrders = windowOrders.Where(o => o.Status != OrderStatus.Cancelled).ToList();

        var totalRevenue = paidOrders.Sum(o => o.Total);
        var totalOrders = paidOrders.Count;
        var aov = totalOrders == 0 ? 0 : Math.Round(totalRevenue / totalOrders, 2);
        var unitsSold = paidOrders.SelectMany(o => o.Items).Sum(i => i.Quantity);

        // Catalog metrics are not date-bound.
        var totalProducts = await _db.Products.CountAsync();
        var lowStock = await _db.Products.CountAsync(p => p.StockQuantity < LowStockThreshold);

        var totalCustomers = windowOrders.Select(o => o.CustomerEmail.ToLower()).Distinct().Count();
        var pendingOrders = windowOrders.Count(o =>
            o.Status is OrderStatus.Pending or OrderStatus.Confirmed or OrderStatus.OutForDelivery);

        // Revenue per day across the range (capped so charts stay readable).
        var revenueByDay = new List<TimePoint>();
        var rangeDays = (to - from).Days + 1;
        var showFormat = rangeDays > 120 ? "MMM yyyy" : "d MMM";
        if (rangeDays > 120)
        {
            // Bucket by month for very long ranges.
            revenueByDay = paidOrders
                .GroupBy(o => new DateTime(o.CreatedAt.Year, o.CreatedAt.Month, 1))
                .OrderBy(g => g.Key)
                .Select(g => new TimePoint(g.Key.ToString(showFormat), g.Sum(o => o.Total)))
                .ToList();
        }
        else
        {
            for (var day = from; day <= to; day = day.AddDays(1))
            {
                var d = day;
                var dayRevenue = paidOrders.Where(o => o.CreatedAt.Date == d).Sum(o => o.Total);
                revenueByDay.Add(new TimePoint(d.ToString(showFormat), dayRevenue));
            }
        }

        var ordersByStatus = Enum.GetValues<OrderStatus>()
            .Select(st => new NamedValue(SplitPascal(st.ToString()), windowOrders.Count(o => o.Status == st)))
            .Where(x => x.Value > 0)
            .ToList();

        var lineItems = paidOrders.SelectMany(o => o.Items).ToList();

        var topProducts = lineItems
            .GroupBy(i => new { i.ProductId, i.ProductName, i.ImageUrl })
            .Select(g => new TopProduct(
                g.Key.ProductId, g.Key.ProductName, g.Key.ImageUrl,
                g.Sum(i => i.Quantity), g.Sum(i => i.LineTotal)))
            .OrderByDescending(p => p.QuantitySold)
            .Take(5)
            .ToList();

        // Revenue by category (maps line items to their product's category).
        var productCategories = await _db.Products
            .Include(p => p.Category)
            .AsNoTracking()
            .ToDictionaryAsync(p => p.Id, p => p.Category!.Name);

        var revenueByCategory = lineItems
            .GroupBy(i => productCategories.TryGetValue(i.ProductId, out var name) ? name : "Other")
            .Select(g => new NamedValue(g.Key, g.Sum(i => i.LineTotal)))
            .OrderByDescending(x => x.Value)
            .ToList();

        var recentOrders = windowOrders
            .OrderByDescending(o => o.CreatedAt)
            .Take(8)
            .Select(o => new RecentOrder(o.OrderNumber, o.CustomerName, o.Total, SplitPascal(o.Status.ToString()), o.CreatedAt))
            .ToList();

        return new AnalyticsSummary(
            from, to,
            totalRevenue, totalOrders, aov, totalProducts, totalCustomers,
            pendingOrders, lowStock, unitsSold,
            revenueByDay, ordersByStatus, topProducts, revenueByCategory, recentOrders);
    }

    /// <summary>Turns "OutForDelivery" into "Out For Delivery".</summary>
    private static string SplitPascal(string value) =>
        System.Text.RegularExpressions.Regex.Replace(value, "(\\B[A-Z])", " $1");
}
