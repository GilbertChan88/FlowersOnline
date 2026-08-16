using FlowerShop.Web.Data;
using FlowerShop.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Web.ViewComponents;

/// <summary>Renders the primary navigation / mega-menu from the category list.</summary>
public class CategoryNavViewComponent : ViewComponent
{
    private readonly AppDbContext _db;
    public CategoryNavViewComponent(AppDbContext db) => _db = db;

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var categories = await _db.Categories
            .OrderBy(c => c.DisplayOrder)
            .ToListAsync();

        var occasions = await _db.Occasions
            .OrderBy(o => o.DisplayOrder)
            .ToListAsync();

        return View(new CategoryNavModel(categories, occasions));
    }
}

public record CategoryNavModel(List<Category> Categories, List<Occasion> Occasions);
