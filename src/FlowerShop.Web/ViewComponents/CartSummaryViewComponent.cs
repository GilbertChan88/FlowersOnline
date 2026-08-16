using FlowerShop.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace FlowerShop.Web.ViewComponents;

/// <summary>Renders the cart icon with the current item count badge.</summary>
public class CartSummaryViewComponent : ViewComponent
{
    private readonly ICartService _cart;
    public CartSummaryViewComponent(ICartService cart) => _cart = cart;

    public IViewComponentResult Invoke()
    {
        var cart = _cart.GetCart();
        return View(cart);
    }
}
