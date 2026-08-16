using FlowerShop.Web.Data;
using FlowerShop.Web.Models;
using FlowerShop.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Web.Pages.Checkout;

/// <summary>
/// Landing page for Stripe's <c>success_url</c>. Verifies the Checkout Session
/// was actually paid before marking the order confirmed, then forwards to the
/// standard order confirmation.
/// </summary>
public class SuccessModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IPaymentService _payments;
    private readonly ICartService _cart;

    public SuccessModel(AppDbContext db, IPaymentService payments, ICartService cart)
    {
        _db = db;
        _payments = payments;
        _cart = cart;
    }

    public async Task<IActionResult> OnGetAsync(string? orderNumber, string? session_id)
    {
        if (string.IsNullOrWhiteSpace(orderNumber))
            return RedirectToPage("/Index");

        var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderNumber == orderNumber);
        if (order is null) return RedirectToPage("/Index");

        // Confirm with Stripe that the session was paid (defence in depth; the
        // webhook is the source of truth but this covers the redirect path too).
        if (order.PaymentStatus != PaymentStatus.Paid && !string.IsNullOrWhiteSpace(session_id))
        {
            var result = await _payments.GetSessionResultAsync(session_id);
            if (result.Paid)
            {
                order.PaymentStatus = PaymentStatus.Paid;
                order.Status = OrderStatus.Confirmed;
                order.PaymentIntentId = result.PaymentIntentId;
                await _db.SaveChangesAsync();
            }
        }

        // Clear the cart now that payment has completed.
        _cart.Clear();

        return RedirectToPage("/Checkout/Confirmation", new { orderNumber = order.OrderNumber });
    }
}
