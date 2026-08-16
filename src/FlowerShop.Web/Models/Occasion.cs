using System.ComponentModel.DataAnnotations;

namespace FlowerShop.Web.Models;

/// <summary>
/// An occasion a gift can be filtered by (Birthday, Anniversary, Get Well, etc.).
/// Products can belong to multiple occasions.
/// </summary>
public class Occasion
{
    public int Id { get; set; }

    [Required, MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(140)]
    public string Slug { get; set; } = string.Empty;

    public int DisplayOrder { get; set; }

    public ICollection<Product> Products { get; set; } = new List<Product>();
}
