using System.ComponentModel.DataAnnotations;
using FlowerShop.Web.Controllers;
using FlowerShop.Web.Data;
using FlowerShop.Web.Models;
using FlowerShop.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FlowerShop.Web.Pages.Checkout;

public class IndexModel : PageModel
{
    private readonly ICartService _cart;
    private readonly AppDbContext _db;
    private readonly IPaymentService _payments;

    public IndexModel(ICartService cart, AppDbContext db, IPaymentService payments)
    {
        _cart = cart;
        _db = db;
        _payments = payments;
    }

    public Models.Cart Cart { get; private set; } = new();

    /// <summary>Whether card payment via Stripe is available.</summary>
    public bool PaymentEnabled => _payments.IsEnabled;

    [BindProperty] public CheckoutInput Input { get; set; } = new();

    public class CheckoutInput
    {
        [Required, Display(Name = "Your name")] public string CustomerName { get; set; } = string.Empty;
        [Required, EmailAddress, Display(Name = "Email")] public string CustomerEmail { get; set; } = string.Empty;
        [Phone, Display(Name = "Your phone")] public string? CustomerPhone { get; set; }

        [Required, Display(Name = "Recipient name")] public string RecipientName { get; set; } = string.Empty;
        [Required, Display(Name = "Delivery address")] public string DeliveryAddress { get; set; } = string.Empty;
        [Phone, Display(Name = "Recipient phone")] public string? RecipientPhone { get; set; }

        [Required, DataType(DataType.Date), Display(Name = "Delivery date")]
        public DateTime DeliveryDate { get; set; } = DateTime.Today.AddDays(1);

        [Display(Name = "Gift message")] public string? GiftMessage { get; set; }
    }

    public IActionResult OnGet()
    {
        Cart = _cart.GetCart();
        if (Cart.Items.Count == 0) return RedirectToPage("/Cart/Index");
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        Cart = _cart.GetCart();
        if (Cart.Items.Count == 0) return RedirectToPage("/Cart/Index");
        if (!ModelState.IsValid) return Page();

        var order = new Order
        {
            OrderNumber = OrdersController.GenerateOrderNumber(),
            CustomerName = Input.CustomerName,
            CustomerEmail = Input.CustomerEmail,
            CustomerPhone = Input.CustomerPhone,
            RecipientName = Input.RecipientName,
            DeliveryAddress = Input.DeliveryAddress,
            RecipientPhone = Input.RecipientPhone,
            DeliveryDate = Input.DeliveryDate,
            GiftMessage = Input.GiftMessage,
            Subtotal = Cart.Subtotal,
            DeliveryFee = Cart.DeliveryFee,
            Total = Cart.Total,
        };

        foreach (var item in Cart.Items)
        {
            order.Items.Add(new OrderItem
            {
                ProductId = item.ProductId,
                ProductName = item.Name,
                ImageUrl = item.ImageUrl,
                UnitPrice = item.UnitPrice,
                Quantity = item.Quantity
            });
        }

        if (_payments.IsEnabled)
        {
            // Persist as pending, then hand off to Stripe's hosted checkout.
            order.Status = OrderStatus.Pending;
            order.PaymentStatus = PaymentStatus.Unpaid;
            _db.Orders.Add(order);
            await _db.SaveChangesAsync();

            var baseUrl = $"{Request.Scheme}://{Request.Host}";
            var successUrl = $"{baseUrl}/Checkout/Success?orderNumber={order.OrderNumber}&session_id={{CHECKOUT_SESSION_ID}}";
            var cancelUrl = $"{baseUrl}/Checkout/Cancelled?orderNumber={order.OrderNumber}";

            try
            {
                var checkoutUrl = await _payments.CreateCheckoutUrlAsync(order, successUrl, cancelUrl);
                await _db.SaveChangesAsync(); // save the Stripe session id set on the order

                // Cart is cleared only after successful payment (see Success page).
                return Redirect(checkoutUrl);
            }
            catch (Exception)
            {
                // Roll back the pending order so we don't leave clutter, and let
                // the customer try again.
                _db.Orders.Remove(order);
                await _db.SaveChangesAsync();
                ModelState.AddModelError(string.Empty,
                    "We couldn't reach the payment provider. Please try again in a moment.");
                return Page();
            }
        }

        // No Stripe configured: treat as a paid demo order.
        order.Status = OrderStatus.Confirmed;
        order.PaymentStatus = PaymentStatus.Paid;
        _db.Orders.Add(order);
        await _db.SaveChangesAsync();
        _cart.Clear();

        return RedirectToPage("/Checkout/Confirmation", new { orderNumber = order.OrderNumber });
    }
}
