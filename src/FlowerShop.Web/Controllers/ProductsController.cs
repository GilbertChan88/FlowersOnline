using FlowerShop.Web.Data;
using FlowerShop.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Web.Controllers;

/// <summary>Public catalog API for products.</summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ProductsController : ControllerBase
{
    private readonly AppDbContext _db;
    public ProductsController(AppDbContext db) => _db = db;

    /// <summary>List products with optional filtering, sorting and paging.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProductDto>>> Get(
        [FromQuery] string? category,
        [FromQuery] string? occasion,
        [FromQuery] string? collection,
        [FromQuery] string? search,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] string? sort,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 24)
    {
        var query = _db.Products
            .Include(p => p.Category)
            .Include(p => p.Occasions)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(p => p.Category!.Slug == category);

        if (!string.IsNullOrWhiteSpace(occasion))
            query = query.Where(p => p.Occasions.Any(o => o.Slug == occasion));

        if (!string.IsNullOrWhiteSpace(collection))
            query = query.Where(p => p.Collection == collection);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Name.Contains(search) || p.Description!.Contains(search));

        if (minPrice.HasValue) query = query.Where(p => p.Price >= minPrice.Value);
        if (maxPrice.HasValue) query = query.Where(p => p.Price <= maxPrice.Value);

        query = sort switch
        {
            "price-asc" => query.OrderBy(p => p.Price),
            "price-desc" => query.OrderByDescending(p => p.Price),
            "rating" => query.OrderByDescending(p => p.Rating),
            "newest" => query.OrderByDescending(p => p.CreatedAt),
            _ => query.OrderByDescending(p => p.IsBestSeller).ThenByDescending(p => p.Rating)
        };

        if (page < 1) page = 1;
        if (pageSize is < 1 or > 100) pageSize = 24;

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => ProductDto.From(p))
            .ToListAsync();

        return Ok(items);
    }

    /// <summary>Get a single product by its numeric id.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductDto>> GetById(int id)
    {
        var product = await _db.Products
            .Include(p => p.Category)
            .Include(p => p.Occasions)
            .FirstOrDefaultAsync(p => p.Id == id);

        return product is null ? NotFound() : Ok(ProductDto.From(product));
    }

    /// <summary>Get a single product by its slug.</summary>
    [HttpGet("by-slug/{slug}")]
    public async Task<ActionResult<ProductDto>> GetBySlug(string slug)
    {
        var product = await _db.Products
            .Include(p => p.Category)
            .Include(p => p.Occasions)
            .FirstOrDefaultAsync(p => p.Slug == slug);

        return product is null ? NotFound() : Ok(ProductDto.From(product));
    }
}
