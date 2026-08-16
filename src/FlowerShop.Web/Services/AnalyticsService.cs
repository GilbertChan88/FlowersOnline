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
    Task<AnalyticsSummary> GetSummaryAsync(int revenueDays = 14);
}

public class AnalyticsService : IAnalyticsService
{
    private const decimal LowStockThreshold = 20;
    private readonly AppDbContext _db;

    public AnalyticsService(AppDbContext db) => _db = db;

    public async Task<AnalyticsSummary> GetSummaryAsync(int revenueDays = 14)
    {
        // Revenue is recognised for every order that has not been cancelled.
        var orders = await _db.Orders
            .Include(o => o.Items)
            .AsNoTracking()
            .ToListAsync();

        var paidOrders = orders.Where(o => o.Status != OrderStatus.Cancelled).ToList();

        var totalRevenue = paidOrders.Sum(o => o.Total);
        var totalOrders = paidOrders.Count;
        var aov = totalOrders == 0 ? 0 : Math.Round(totalRevenue / totalOrders, 2);
        var unitsSold = paidOrders.SelectMany(o => o.Items).Sum(i => i.Quantity);

        var totalProducts = await _db.Products.CountAsync();
        var totalCustomers = orders.Select(o => o.CustomerEmail.ToLower()).Distinct().Count();
        var pendingOrders = orders.Count(o =>
            o.Status is OrderStatus.Pending or OrderStatus.Confirmed or OrderStatus.OutForDelivery);
        var lowStock = await _db.Products.CountAsync(p => p.StockQuantity < LowStockThreshold);

        // Revenue for each of the last N days (inclusive of today).
        var today = DateTime.UtcNow.Date;
        var revenueByDay = new List<TimePoint>();
        for (int i = revenueDays - 1; i >= 0; i--)
        {
            var day = today.AddDays(-i);
            var dayRevenue = paidOrders
                .Where(o => o.CreatedAt.Date == day)
                .Sum(o => o.Total);
            revenueByDay.Add(new TimePoint(day.ToString("d MMM"), dayRevenue));
        }

        var ordersByStatus = Enum.GetValues<OrderStatus>()
            .Select(s => new NamedValue(SplitPascal(s.ToString()), orders.Count(o => o.Status == s)))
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

        var recentOrders = orders
            .OrderByDescending(o => o.CreatedAt)
            .Take(8)
            .Select(o => new RecentOrder(o.OrderNumber, o.CustomerName, o.Total, SplitPascal(o.Status.ToString()), o.CreatedAt))
            .ToList();

        return new AnalyticsSummary(
            totalRevenue, totalOrders, aov, totalProducts, totalCustomers,
            pendingOrders, lowStock, unitsSold,
            revenueByDay, ordersByStatus, topProducts, revenueByCategory, recentOrders);
    }

    /// <summary>Turns "OutForDelivery" into "Out For Delivery".</summary>
    private static string SplitPascal(string value) =>
        System.Text.RegularExpressions.Regex.Replace(value, "(\\B[A-Z])", " $1");
}
