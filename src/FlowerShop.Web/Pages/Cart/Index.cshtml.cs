using FlowerShop.Web.Models;
using FlowerShop.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FlowerShop.Web.Pages.Cart;

public class IndexModel : PageModel
{
    private readonly ICartService _cart;
    public IndexModel(ICartService cart) => _cart = cart;

    public Models.Cart Cart { get; private set; } = new();

    public void OnGet() => Cart = _cart.GetCart();

    public IActionResult OnPostUpdate(int productId, int quantity)
    {
        _cart.UpdateQuantity(productId, quantity);
        return RedirectToPage();
    }

    public IActionResult OnPostRemove(int productId)
    {
        _cart.Remove(productId);
        return RedirectToPage();
    }

    public IActionResult OnPostClear()
    {
        _cart.Clear();
        return RedirectToPage();
    }
}
