namespace FlowerShop.Web.Models;

/// <summary>Lightweight product shape returned by the public Web API.</summary>
public record ProductDto(
    int Id,
    string Name,
    string Slug,
    string? Description,
    decimal Price,
    decimal? OldPrice,
    bool IsOnSale,
    int DiscountPercent,
    string? ImageUrl,
    string? Collection,
    double Rating,
    int ReviewCount,
    int OptionsCount,
    bool IsNew,
    bool IsBestSeller,
    bool SameDayDelivery,
    string Category,
    string CategorySlug,
    IEnumerable<string> Occasions)
{
    public static ProductDto From(Product p) => new(
        p.Id, p.Name, p.Slug, p.Description, p.Price, p.OldPrice, p.IsOnSale,
        p.DiscountPercent, p.ImageUrl, p.Collection, p.Rating, p.ReviewCount,
        p.OptionsCount, p.IsNew, p.IsBestSeller, p.SameDayDelivery,
        p.Category?.Name ?? string.Empty, p.Category?.Slug ?? string.Empty,
        p.Occasions.Select(o => o.Name));
}

public record CategoryDto(int Id, string Name, string Slug, string? Description, string? Icon, int ProductCount)
{
    public static CategoryDto From(Category c) => new(
        c.Id, c.Name, c.Slug, c.Description, c.Icon, c.Products?.Count ?? 0);
}

// ---- Cart API contracts ----
public record AddToCartRequest(int ProductId, int Quantity = 1);
public record UpdateCartRequest(int ProductId, int Quantity);

// ---- Order API contracts ----
public record CheckoutItemDto(int ProductId, int Quantity);

public record CreateOrderRequest(
    string CustomerName,
    string CustomerEmail,
    string? CustomerPhone,
    string RecipientName,
    string DeliveryAddress,
    string? RecipientPhone,
    DateTime DeliveryDate,
    string? GiftMessage,
    List<CheckoutItemDto>? Items);
