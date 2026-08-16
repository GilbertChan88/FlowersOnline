using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FlowerShop.Web.Models;

/// <summary>
/// A sellable gift or flower arrangement displayed on the storefront.
/// </summary>
public class Product
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(220)]
    public string Slug { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    /// <summary>Current selling price in SGD.</summary>
    [Column(TypeName = "decimal(10,2)")]
    public decimal Price { get; set; }

    /// <summary>Original price when the item is discounted (null if not on sale).</summary>
    [Column(TypeName = "decimal(10,2)")]
    public decimal? OldPrice { get; set; }

    /// <summary>Primary product image URL.</summary>
    [MaxLength(500)]
    public string? ImageUrl { get; set; }

    /// <summary>Marketing collection this item belongs to (e.g. "Hat Box", "Combos").</summary>
    [MaxLength(120)]
    public string? Collection { get; set; }

    /// <summary>Average customer rating (0-5).</summary>
    public double Rating { get; set; }

    public int ReviewCount { get; set; }

    /// <summary>Number of size/variation options available for the product.</summary>
    public int OptionsCount { get; set; }

    public bool IsNew { get; set; }

    public bool IsBestSeller { get; set; }

    /// <summary>Whether the item qualifies for same-day / express delivery.</summary>
    public bool SameDayDelivery { get; set; }

    public int StockQuantity { get; set; } = 100;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    public ICollection<Occasion> Occasions { get; set; } = new List<Occasion>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();

    /// <summary>True when the product is discounted.</summary>
    [NotMapped]
    public bool IsOnSale => OldPrice.HasValue && OldPrice.Value > Price;

    /// <summary>Percentage saved when on sale, rounded to a whole number.</summary>
    [NotMapped]
    public int DiscountPercent =>
        IsOnSale ? (int)Math.Round((OldPrice!.Value - Price) / OldPrice.Value * 100) : 0;
}
