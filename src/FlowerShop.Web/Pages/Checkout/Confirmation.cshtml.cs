using FlowerShop.Web.Data;
using FlowerShop.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Web.Pages.Checkout;

public class ConfirmationModel : PageModel
{
    private readonly AppDbContext _db;
    public ConfirmationModel(AppDbContext db) => _db = db;

    public Order Order { get; private set; } = default!;

    public async Task<IActionResult> OnGetAsync(string orderNumber)
    {
        var order = await _db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber);

        if (order is null) return RedirectToPage("/Index");
        Order = order;
        return Page();
    }
}
