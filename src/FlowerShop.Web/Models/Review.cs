using System.ComponentModel.DataAnnotations;

namespace FlowerShop.Web.Models;

/// <summary>A customer review left against a product.</summary>
public class Review
{
    public int Id { get; set; }

    [Required, MaxLength(120)]
    public string Author { get; set; } = string.Empty;

    [Range(1, 5)]
    public int Rating { get; set; }

    [MaxLength(1500)]
    public string? Comment { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int ProductId { get; set; }
    public Product? Product { get; set; }
}
