using System.ComponentModel.DataAnnotations;

namespace FlowerShop.Web.Models;

/// <summary>
/// A top-level shopping category shown in the mega-menu and the round
/// category shortcuts on the home page (e.g. Birthday, Anniversary, Flowers).
/// </summary>
public class Category
{
    public int Id { get; set; }

    [Required, MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    /// <summary>URL-friendly identifier, e.g. "birthday-flowers".</summary>
    [Required, MaxLength(140)]
    public string Slug { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    /// <summary>Emoji or short icon used for the round shortcut chips.</summary>
    [MaxLength(16)]
    public string? Icon { get; set; }

    /// <summary>Controls ordering in the navigation and shortcut rows.</summary>
    public int DisplayOrder { get; set; }

    /// <summary>Whether the category is shown in the featured shortcut row.</summary>
    public bool IsFeatured { get; set; }

    public ICollection<Product> Products { get; set; } = new List<Product>();
}
