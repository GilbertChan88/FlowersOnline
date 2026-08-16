namespace FlowerShop.Web.Models;

/// <summary>A single line held in the session-based shopping cart.</summary>
public class CartItem
{
    public int ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }

    public decimal LineTotal => UnitPrice * Quantity;
}

/// <summary>
/// The full cart, serialized into the user's session. Provides derived
/// totals used by the cart, checkout and header badge.
/// </summary>
public class Cart
{
    public List<CartItem> Items { get; set; } = new();

    public int TotalQuantity => Items.Sum(i => i.Quantity);

    public decimal Subtotal => Items.Sum(i => i.LineTotal);

    /// <summary>Free delivery over S$80, otherwise a flat S$9.90 fee.</summary>
    public decimal DeliveryFee => Items.Count == 0 || Subtotal >= 80m ? 0m : 9.90m;

    public decimal Total => Subtotal + DeliveryFee;
}
