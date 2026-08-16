using FlowerShop.Web.Data;
using FlowerShop.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Web.Pages.Products;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    public IndexModel(AppDbContext db) => _db = db;

    // Filters (bound from the query string).
    [BindProperty(SupportsGet = true)] public string? Category { get; set; }
    [BindProperty(SupportsGet = true)] public string? Occasion { get; set; }
    [BindProperty(SupportsGet = true)] public string? Collection { get; set; }
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public decimal? MinPrice { get; set; }
    [BindProperty(SupportsGet = true)] public decimal? MaxPrice { get; set; }
    [BindProperty(SupportsGet = true)] public string? Sort { get; set; }
    [BindProperty(SupportsGet = true, Name = "page")] public int PageNumber { get; set; } = 1;

    public const int PageSize = 12;

    public List<Product> Products { get; private set; } = new();
    public List<Category> Categories { get; private set; } = new();
    public List<Occasion> Occasions { get; private set; } = new();
    public int TotalCount { get; private set; }
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);

    public string Heading { get; private set; } = "Fresh Flowers Online";
    public string? Intro { get; private set; }

    public async Task OnGetAsync()
    {
        Categories = await _db.Categories.OrderBy(c => c.DisplayOrder).ToListAsync();
        Occasions = await _db.Occasions.OrderBy(o => o.DisplayOrder).ToListAsync();

        var query = _db.Products
            .Include(p => p.Category)
            .Include(p => p.Occasions)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(Category))
        {
            query = query.Where(p => p.Category!.Slug == Category);
            var cat = Categories.FirstOrDefault(c => c.Slug == Category);
            if (cat is not null) { Heading = cat.Name; Intro = cat.Description; }
        }

        if (!string.IsNullOrWhiteSpace(Occasion))
        {
            query = query.Where(p => p.Occasions.Any(o => o.Slug == Occasion));
            var occ = Occasions.FirstOrDefault(o => o.Slug == Occasion);
            if (occ is not null) Heading = $"{occ.Name} Gifts";
        }

        if (!string.IsNullOrWhiteSpace(Collection))
        {
            query = query.Where(p => p.Collection == Collection);
            Heading = Collection;
        }

        if (!string.IsNullOrWhiteSpace(Search))
        {
            query = query.Where(p => p.Name.Contains(Search) || p.Description!.Contains(Search));
            Heading = $"Results for \u201c{Search}\u201d";
        }

        if (MinPrice.HasValue) query = query.Where(p => p.Price >= MinPrice.Value);
        if (MaxPrice.HasValue) query = query.Where(p => p.Price <= MaxPrice.Value);

        query = Sort switch
        {
            "price-asc" => query.OrderBy(p => p.Price),
            "price-desc" => query.OrderByDescending(p => p.Price),
            "rating" => query.OrderByDescending(p => p.Rating),
            "newest" => query.OrderByDescending(p => p.CreatedAt),
            _ => query.OrderByDescending(p => p.IsBestSeller).ThenByDescending(p => p.Rating)
        };

        TotalCount = await query.CountAsync();

        if (PageNumber < 1) PageNumber = 1;

        Products = await query
            .Skip((PageNumber - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();
    }

    /// <summary>Builds a query-string dictionary for pagination links, preserving filters.</summary>
    public Dictionary<string, string?> RouteFor(int page)
    {
        var route = new Dictionary<string, string?>();
        if (!string.IsNullOrWhiteSpace(Category)) route["category"] = Category;
        if (!string.IsNullOrWhiteSpace(Occasion)) route["occasion"] = Occasion;
        if (!string.IsNullOrWhiteSpace(Collection)) route["collection"] = Collection;
        if (!string.IsNullOrWhiteSpace(Search)) route["search"] = Search;
        if (MinPrice.HasValue) route["minPrice"] = MinPrice.Value.ToString();
        if (MaxPrice.HasValue) route["maxPrice"] = MaxPrice.Value.ToString();
        if (!string.IsNullOrWhiteSpace(Sort)) route["sort"] = Sort;
        route["page"] = page.ToString();
        return route;
    }
}
