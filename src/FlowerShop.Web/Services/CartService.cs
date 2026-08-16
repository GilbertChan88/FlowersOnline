using FlowerShop.Web.Data;
using FlowerShop.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Web.Services;

public interface ICartService
{
    Cart GetCart();
    Task<Cart> AddAsync(int productId, int quantity = 1);
    Cart UpdateQuantity(int productId, int quantity);
    Cart Remove(int productId);
    void Clear();
}

/// <summary>
/// Manages the shopping cart in the current user's session. The cart is
/// intentionally not persisted to the database so anonymous visitors can shop
/// without an account.
/// </summary>
public class CartService : ICartService
{
    private const string CartKey = "FlowerShop.Cart";

    private readonly IHttpContextAccessor _http;
    private readonly AppDbContext _db;

    public CartService(IHttpContextAccessor http, AppDbContext db)
    {
        _http = http;
        _db = db;
    }

    private ISession Session =>
        _http.HttpContext?.Session
        ?? throw new InvalidOperationException("Session is not available.");

    public Cart GetCart() => Session.GetObject<Cart>(CartKey) ?? new Cart();

    private void Save(Cart cart) => Session.SetObject(CartKey, cart);

    public async Task<Cart> AddAsync(int productId, int quantity = 1)
    {
        if (quantity < 1) quantity = 1;

        var cart = GetCart();
        var existing = cart.Items.FirstOrDefault(i => i.ProductId == productId);

        if (existing is not null)
        {
            existing.Quantity += quantity;
        }
        else
        {
            var product = await _db.Products.AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == productId);
            if (product is null) return cart;

            cart.Items.Add(new CartItem
            {
                ProductId = product.Id,
                Name = product.Name,
                Slug = product.Slug,
                ImageUrl = product.ImageUrl,
                UnitPrice = product.Price,
                Quantity = quantity
            });
        }

        Save(cart);
        return cart;
    }

    public Cart UpdateQuantity(int productId, int quantity)
    {
        var cart = GetCart();
        var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
        if (item is not null)
        {
            if (quantity <= 0) cart.Items.Remove(item);
            else item.Quantity = quantity;
            Save(cart);
        }
        return cart;
    }

    public Cart Remove(int productId)
    {
        var cart = GetCart();
        cart.Items.RemoveAll(i => i.ProductId == productId);
        Save(cart);
        return cart;
    }

    public void Clear() => Session.Remove(CartKey);
}
