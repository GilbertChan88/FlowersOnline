using FlowerShop.Web.Data;
using FlowerShop.Web.Models;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Web.Pages;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    public IndexModel(AppDbContext db) => _db = db;

    public List<Category> FeaturedCategories { get; private set; } = new();

    /// <summary>Products grouped by their marketing collection, in display order.</summary>
    public Dictionary<string, List<Product>> Collections { get; private set; } = new();

    public async Task OnGetAsync()
    {
        FeaturedCategories = await _db.Categories
            .Where(c => c.IsFeatured)
            .OrderBy(c => c.DisplayOrder)
            .ToListAsync();

        // The home page mirrors the reference site's collection rows.
        var wanted = new[] { "Birthday Gifts", "Hat Box", "Combos", "Personalised Box" };

        var products = await _db.Products
            .Where(p => p.Collection != null && wanted.Contains(p.Collection))
            .ToListAsync();

        Collections = wanted
            .ToDictionary(
                key => key,
                key => products.Where(p => p.Collection == key).Take(8).ToList());
    }
}
