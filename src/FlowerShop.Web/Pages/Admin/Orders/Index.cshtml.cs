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

    public async Task OnGetAsync()
    {
        var query = _db.Orders.Include(o => o.Items).AsQueryable();
        if (Status is not null)
            query = query.Where(o => o.Status == Status);

        Orders = await query
            .OrderByDescending(o => o.CreatedAt)
            .Take(200)
            .ToListAsync();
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
        return RedirectToPage(new { status = Status });
    }
}
