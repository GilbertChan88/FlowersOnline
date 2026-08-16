using FlowerShop.Web.Data;
using FlowerShop.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Web.Pages.Checkout;

/// <summary>Landing page for Stripe's <c>cancel_url</c>. The order stays pending
/// so the customer can retry from their cart.</summary>
public class CancelledModel : PageModel
{
    private readonly AppDbContext _db;
    public CancelledModel(AppDbContext db) => _db = db;

    public Order? Order { get; private set; }

    public async Task OnGetAsync(string? orderNumber)
    {
        if (!string.IsNullOrWhiteSpace(orderNumber))
            Order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderNumber == orderNumber);
    }
}
