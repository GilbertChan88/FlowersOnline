using FlowerShop.Web.Data;
using FlowerShop.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Web.Pages.Products;

public class DetailsModel : PageModel
{
    private readonly AppDbContext _db;
    public DetailsModel(AppDbContext db) => _db = db;

    public Product Product { get; private set; } = default!;
    public List<Product> Related { get; private set; } = new();

    public async Task<IActionResult> OnGetAsync(string slug)
    {
        var product = await _db.Products
            .Include(p => p.Category)
            .Include(p => p.Occasions)
            .Include(p => p.Reviews)
            .FirstOrDefaultAsync(p => p.Slug == slug);

        if (product is null) return NotFound();
        Product = product;

        Related = await _db.Products
            .Where(p => p.CategoryId == product.CategoryId && p.Id != product.Id)
            .OrderByDescending(p => p.Rating)
            .Take(4)
            .ToListAsync();

        return Page();
    }
}
