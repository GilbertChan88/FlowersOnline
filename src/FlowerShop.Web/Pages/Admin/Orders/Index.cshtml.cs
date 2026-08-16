using System.Text;
using FlowerShop.Web.Data;
using FlowerShop.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Web.Pages.Admin.Orders;

public class IndexModel : AdminPageModel
{
    private readonly AppDbContext _db;
    public IndexModel(AppDbContext db) => _db = db;

    public List<Order> Orders { get; private set; } = new();

    [BindProperty(SupportsGet = true)] public OrderStatus? Status { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? From { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? To { get; set; }

    private IQueryable<Order> BuildQuery()
    {
        var query = _db.Orders.Include(o => o.Items).AsQueryable();

        if (Status is not null)
            query = query.Where(o => o.Status == Status);

        if (From is not null)
            query = query.Where(o => o.CreatedAt >= From.Value.Date);

        if (To is not null)
        {
            var toExclusive = To.Value.Date.AddDays(1);
            query = query.Where(o => o.CreatedAt < toExclusive);
        }

        return query.OrderByDescending(o => o.CreatedAt);
    }

    public async Task OnGetAsync()
    {
        Orders = await BuildQuery().Take(300).ToListAsync();
    }

    public async Task<IActionResult> OnPostUpdateStatusAsync(int id, OrderStatus status)
    {
        var order = await _db.Orders.FindAsync(id);
        if (order is not null)
        {
            order.Status = status;
            await _db.SaveChangesAsync();
            TempData["Flash"] = $"Order {order.OrderNumber} marked as {status}.";
        }
        return RedirectToPage(new { status = Status, from = From, to = To });
    }

    /// <summary>Streams the currently-filtered orders as a CSV download.</summary>
    public async Task<IActionResult> OnGetExportAsync()
    {
        var orders = await BuildQuery().ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", new[]
        {
            "Order Number", "Status", "Payment", "Created (UTC)", "Delivery Date",
            "Customer Name", "Customer Email", "Customer Phone",
            "Recipient Name", "Recipient Phone", "Delivery Address",
            "Items", "Item Count", "Subtotal", "Delivery Fee", "Total", "Gift Message"
        }));

        foreach (var o in orders)
        {
            var itemList = string.Join(" | ", o.Items.Select(i => $"{i.Quantity}x {i.ProductName}"));
            var row = new[]
            {
                o.OrderNumber,
                o.Status.ToString(),
                o.PaymentStatus.ToString(),
                o.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
                o.DeliveryDate.ToString("yyyy-MM-dd"),
                o.CustomerName,
                o.CustomerEmail,
                o.CustomerPhone ?? "",
                o.RecipientName,
                o.RecipientPhone ?? "",
                o.DeliveryAddress,
                itemList,
                o.Items.Sum(i => i.Quantity).ToString(),
                o.Subtotal.ToString("0.00"),
                o.DeliveryFee.ToString("0.00"),
                o.Total.ToString("0.00"),
                o.GiftMessage ?? ""
            };
            sb.AppendLine(string.Join(",", row.Select(Csv)));
        }

        // UTF-8 BOM so Excel opens accented characters correctly.
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        var fileName = $"orders-{DateTime.UtcNow:yyyyMMdd-HHmm}.csv";
        return File(bytes, "text/csv", fileName);
    }

    /// <summary>Escapes a value for CSV (quotes when it contains a comma, quote or newline).</summary>
    private static string Csv(string value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        return value;
    }
}
