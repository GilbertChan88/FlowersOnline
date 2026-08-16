using FlowerShop.Web.Models;
using FlowerShop.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace FlowerShop.Web.Controllers;

/// <summary>Session-based shopping cart API used by the storefront's AJAX calls.</summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class CartController : ControllerBase
{
    private readonly ICartService _cart;
    public CartController(ICartService cart) => _cart = cart;

    [HttpGet]
    public ActionResult<Cart> Get() => Ok(_cart.GetCart());

    [HttpPost("add")]
    public async Task<ActionResult<Cart>> Add([FromBody] AddToCartRequest request)
    {
        var cart = await _cart.AddAsync(request.ProductId, request.Quantity);
        return Ok(cart);
    }

    [HttpPost("update")]
    public ActionResult<Cart> Update([FromBody] UpdateCartRequest request)
        => Ok(_cart.UpdateQuantity(request.ProductId, request.Quantity));

    [HttpPost("remove/{productId:int}")]
    public ActionResult<Cart> Remove(int productId) => Ok(_cart.Remove(productId));

    [HttpPost("clear")]
    public IActionResult Clear()
    {
        _cart.Clear();
        return NoContent();
    }
}
