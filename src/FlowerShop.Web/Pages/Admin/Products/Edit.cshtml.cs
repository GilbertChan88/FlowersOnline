using System.ComponentModel.DataAnnotations;
using FlowerShop.Web.Data;
using FlowerShop.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Web.Pages.Admin.Products;

public class EditModel : AdminPageModel
{
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
    private const long MaxUploadBytes = 5 * 1024 * 1024; // 5 MB

    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;
    public EditModel(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    [BindProperty] public ProductInput Input { get; set; } = new();
    [BindProperty] public int[] SelectedOccasions { get; set; } = Array.Empty<int>();

    /// <summary>Optional uploaded image; when present it overrides the URL field.</summary>
    [BindProperty] public IFormFile? ImageFile { get; set; }

    public SelectList Categories { get; private set; } = default!;
    public List<Occasion> AllOccasions { get; private set; } = new();
    public bool IsNew => Input.Id == 0;

    public class ProductInput
    {
        public int Id { get; set; }

        [Required, StringLength(200)] public string Name { get; set; } = string.Empty;
        [StringLength(220)] public string? Slug { get; set; }
        [StringLength(2000)] public string? Description { get; set; }

        [Range(0.01, 100000)] public decimal Price { get; set; } = 49.00m;
        [Range(0, 100000)] public decimal? OldPrice { get; set; }

        [Required] public int CategoryId { get; set; }
        [StringLength(500)] public string? ImageUrl { get; set; }
        [StringLength(120)] public string? Collection { get; set; }

        [Range(0, 5)] public double Rating { get; set; } = 4.7;
        [Range(0, 100000)] public int ReviewCount { get; set; }
        [Range(0, 20)] public int OptionsCount { get; set; }
        [Range(0, 100000)] public int StockQuantity { get; set; } = 50;

        public bool IsNew { get; set; }
        public bool IsBestSeller { get; set; }
        public bool SameDayDelivery { get; set; } = true;
    }

    private async Task LoadListsAsync()
    {
        Categories = new SelectList(
            await _db.Categories.OrderBy(c => c.DisplayOrder).ToListAsync(),
            nameof(Category.Id), nameof(Category.Name), Input.CategoryId);
        AllOccasions = await _db.Occasions.OrderBy(o => o.DisplayOrder).ToListAsync();
    }

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id is not null)
        {
            var product = await _db.Products
                .Include(p => p.Occasions)
                .FirstOrDefaultAsync(p => p.Id == id);
            if (product is null) return RedirectToPage("Index");

            Input = new ProductInput
            {
                Id = product.Id,
                Name = product.Name,
                Slug = product.Slug,
                Description = product.Description,
                Price = product.Price,
                OldPrice = product.OldPrice,
                CategoryId = product.CategoryId,
                ImageUrl = product.ImageUrl,
                Collection = product.Collection,
                Rating = product.Rating,
                ReviewCount = product.ReviewCount,
                OptionsCount = product.OptionsCount,
                StockQuantity = product.StockQuantity,
                IsNew = product.IsNew,
                IsBestSeller = product.IsBestSeller,
                SameDayDelivery = product.SameDayDelivery,
            };
            SelectedOccasions = product.Occasions.Select(o => o.Id).ToArray();
        }

        await LoadListsAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        // Validate an uploaded file (if any) before checking the rest of the form.
        if (ImageFile is not null && ImageFile.Length > 0)
        {
            var ext = Path.GetExtension(ImageFile.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext))
                ModelState.AddModelError(nameof(ImageFile), "Only JPG, PNG, WEBP or GIF images are allowed.");
            if (ImageFile.Length > MaxUploadBytes)
                ModelState.AddModelError(nameof(ImageFile), "The image must be 5 MB or smaller.");
        }

        if (!ModelState.IsValid)
        {
            await LoadListsAsync();
            return Page();
        }

        var occasions = await _db.Occasions
            .Where(o => SelectedOccasions.Contains(o.Id))
            .ToListAsync();

        var slug = string.IsNullOrWhiteSpace(Input.Slug)
            ? DbSeeder.Slugify(Input.Name)
            : DbSeeder.Slugify(Input.Slug);

        // Ensure slug uniqueness (append the id or a suffix if needed).
        var slugTaken = await _db.Products.AnyAsync(p => p.Slug == slug && p.Id != Input.Id);
        if (slugTaken) slug = $"{slug}-{Guid.NewGuid().ToString()[..4]}";

        // Resolve the image: uploaded file wins, then the URL field, then an
        // auto-picked stock photo based on the product name.
        var resolvedImage = await SaveUploadAsync()
            ?? (string.IsNullOrWhiteSpace(Input.ImageUrl) ? DbSeeder.ImageFor(Input.Name) : Input.ImageUrl);

        if (Input.Id == 0)
        {
            var product = new Product
            {
                Name = Input.Name,
                Slug = slug,
                Description = Input.Description,
                Price = Input.Price,
                OldPrice = Input.OldPrice,
                CategoryId = Input.CategoryId,
                ImageUrl = resolvedImage,
                Collection = Input.Collection,
                Rating = Input.Rating,
                ReviewCount = Input.ReviewCount,
                OptionsCount = Input.OptionsCount,
                StockQuantity = Input.StockQuantity,
                IsNew = Input.IsNew,
                IsBestSeller = Input.IsBestSeller,
                SameDayDelivery = Input.SameDayDelivery,
                Occasions = occasions,
            };
            _db.Products.Add(product);
            await _db.SaveChangesAsync();
            TempData["Flash"] = $"Created \u201c{product.Name}\u201d.";
        }
        else
        {
            var product = await _db.Products
                .Include(p => p.Occasions)
                .FirstOrDefaultAsync(p => p.Id == Input.Id);
            if (product is null) return RedirectToPage("Index");

            product.Name = Input.Name;
            product.Slug = slug;
            product.Description = Input.Description;
            product.Price = Input.Price;
            product.OldPrice = Input.OldPrice;
            product.CategoryId = Input.CategoryId;
            product.ImageUrl = resolvedImage;
            product.Collection = Input.Collection;
            product.Rating = Input.Rating;
            product.ReviewCount = Input.ReviewCount;
            product.OptionsCount = Input.OptionsCount;
            product.StockQuantity = Input.StockQuantity;
            product.IsNew = Input.IsNew;
            product.IsBestSeller = Input.IsBestSeller;
            product.SameDayDelivery = Input.SameDayDelivery;

            product.Occasions.Clear();
            foreach (var occ in occasions) product.Occasions.Add(occ);

            await _db.SaveChangesAsync();
            TempData["Flash"] = $"Updated \u201c{product.Name}\u201d.";
        }

        return RedirectToPage("Index");
    }

    /// <summary>
    /// Persists an uploaded image under wwwroot/uploads/products and returns its
    /// web path, or null when no valid file was uploaded.
    /// </summary>
    private async Task<string?> SaveUploadAsync()
    {
        if (ImageFile is null || ImageFile.Length == 0) return null;

        var ext = Path.GetExtension(ImageFile.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext)) return null;

        var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        var uploadDir = Path.Combine(webRoot, "uploads", "products");
        Directory.CreateDirectory(uploadDir);

        var fileName = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(uploadDir, fileName);

        await using (var stream = System.IO.File.Create(fullPath))
        {
            await ImageFile.CopyToAsync(stream);
        }

        // Web-accessible path (served by UseStaticFiles).
        return $"/uploads/products/{fileName}";
    }
}
