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

    public IndexModel(ICartService cart, AppDbContext db)
    {
        _cart = cart;
        _db = db;
    }

    public Models.Cart Cart { get; private set; } = new();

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
            Status = OrderStatus.Confirmed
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

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        _cart.Clear();

        return RedirectToPage("/Checkout/Confirmation", new { orderNumber = order.OrderNumber });
    }
}
