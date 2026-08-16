using FlowerShop.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Web.Data;

/// <summary>
/// Populates the database with a realistic catalog of flowers and gifts the
/// first time the application runs. Seeding is idempotent: it is skipped if any
/// products already exist.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        await db.Database.MigrateAsync();

        if (await db.Products.AnyAsync())
        {
            // Existing database: upgrade any legacy placeholder images in place
            // so previously-seeded (persistent) databases also get real photos.
            await BackfillImagesAsync(db);
            return;
        }

        // ---------------------------------------------------------------
        // Categories (mega-menu + round shortcut chips on the home page)
        // ---------------------------------------------------------------
        var categories = new List<Category>
        {
            new() { Name = "Birthday",     Slug = "birthday",     Icon = "🎂", Description = "Birthday flowers, cakes and gifts delivered with a smile.",           DisplayOrder = 1,  IsFeatured = true },
            new() { Name = "Anniversary",  Slug = "anniversary",  Icon = "💍", Description = "Celebrate your special milestone with romantic blooms.",             DisplayOrder = 2,  IsFeatured = true },
            new() { Name = "Flowers",      Slug = "flowers",      Icon = "💐", Description = "Fresh, hand-tied bouquets and arrangements for every moment.",       DisplayOrder = 3,  IsFeatured = true },
            new() { Name = "Cakes",        Slug = "cakes",        Icon = "🍰", Description = "Freshly baked cakes and desserts to make the day sweeter.",         DisplayOrder = 4,  IsFeatured = true },
            new() { Name = "Gift Sets",    Slug = "gift-sets",    Icon = "🎁", Description = "Thoughtfully curated gift sets and combos.",                        DisplayOrder = 5,  IsFeatured = true },
            new() { Name = "Hampers",      Slug = "hampers",      Icon = "🧺", Description = "Gourmet hampers and fruit baskets for any occasion.",               DisplayOrder = 6,  IsFeatured = true },
            new() { Name = "Plants",       Slug = "plants",       Icon = "🪴", Description = "Indoor plants and long-lasting greenery.",                          DisplayOrder = 7,  IsFeatured = true },
            new() { Name = "Personalised", Slug = "personalised", Icon = "✨", Description = "Personalised boxes and keepsakes made just for them.",              DisplayOrder = 8,  IsFeatured = true },
            new() { Name = "Condolence",   Slug = "condolence",   Icon = "🕊️", Description = "Sympathy flowers and condolence stands sent with care.",            DisplayOrder = 9,  IsFeatured = true },
            new() { Name = "Wine & Gifts", Slug = "wine-gifts",   Icon = "🍷", Description = "Fine wines paired with flowers and treats.",                        DisplayOrder = 10, IsFeatured = true },
        };
        db.Categories.AddRange(categories);
        await db.SaveChangesAsync();

        Category Cat(string slug) => categories.First(c => c.Slug == slug);

        // ---------------------------------------------------------------
        // Occasions (filter chips)
        // ---------------------------------------------------------------
        var occasions = new List<Occasion>
        {
            new() { Name = "Birthday",        Slug = "birthday",        DisplayOrder = 1 },
            new() { Name = "Anniversary",     Slug = "anniversary",     DisplayOrder = 2 },
            new() { Name = "Love & Romance",  Slug = "love-romance",    DisplayOrder = 3 },
            new() { Name = "Get Well Soon",   Slug = "get-well-soon",   DisplayOrder = 4 },
            new() { Name = "Congratulations", Slug = "congratulations", DisplayOrder = 5 },
            new() { Name = "Grand Opening",   Slug = "grand-opening",   DisplayOrder = 6 },
            new() { Name = "New Born",        Slug = "new-born",        DisplayOrder = 7 },
            new() { Name = "Condolence",      Slug = "condolence",      DisplayOrder = 8 },
            new() { Name = "Thank You",       Slug = "thank-you",       DisplayOrder = 9 },
            new() { Name = "Wedding",         Slug = "wedding",         DisplayOrder = 10 },
        };
        db.Occasions.AddRange(occasions);
        await db.SaveChangesAsync();

        Occasion Occ(string slug) => occasions.First(o => o.Slug == slug);

        // ---------------------------------------------------------------
        // Products
        // ---------------------------------------------------------------
        var random = new Random(20260816);

        // Local helper to build a product with a curated, real product photo.
        Product P(
            string name, decimal price, Category category, string keywords,
            string collection, decimal? oldPrice = null, bool isNew = false,
            bool bestSeller = false, int options = 0, double rating = 4.7,
            int reviews = 0, string? description = null,
            Occasion[]? occ = null)
        {
            occ ??= Array.Empty<Occasion>();
            var slug = Slugify(name);
            var image = ImageFor(keywords);
            var p = new Product
            {
                Name = name,
                Slug = slug,
                Description = description ??
                    $"{name} — a beautifully crafted arrangement, hand-prepared by our florists and delivered fresh. Perfect for expressing exactly how you feel.",
                Price = price,
                OldPrice = oldPrice,
                Category = category,
                ImageUrl = image,
                Collection = collection,
                IsNew = isNew,
                IsBestSeller = bestSeller,
                SameDayDelivery = true,
                OptionsCount = options,
                Rating = rating,
                ReviewCount = reviews == 0 ? random.Next(8, 180) : reviews,
                StockQuantity = random.Next(15, 120),
                Occasions = occ.ToList()
            };
            return p;
        }

        var products = new List<Product>
        {
            // ---- Birthday Gifts – Same Day Delivery ----
            P("Birthday Special Chocolate Cake", 58.90m, Cat("cakes"), "chocolate,cake", "Birthday Gifts", bestSeller: true, options: 2, rating: 5.0, reviews: 64, occ: new[] { Occ("birthday") }),
            P("Birthday Flowers Box", 79.00m, Cat("birthday"), "flower,box,pink", "Birthday Gifts", options: 3, rating: 5.0, reviews: 14, occ: new[] { Occ("birthday") }),
            P("Ferrero Rocher Cake", 89.00m, Cat("cakes"), "ferrero,cake", "Birthday Gifts", options: 2, rating: 4.9, reviews: 41, occ: new[] { Occ("birthday") }),
            P("Champagne & Praline Hamper", 189.00m, Cat("hampers"), "champagne,hamper", "Birthday Gifts", rating: 4.8, occ: new[] { Occ("birthday"), Occ("congratulations") }),
            P("Premium Fruit Basket", 75.00m, Cat("hampers"), "fruit,basket", "Birthday Gifts", rating: 4.7, occ: new[] { Occ("get-well-soon"), Occ("birthday") }),
            P("Susan Girl Perfume Arrangement", 110.00m, Cat("gift-sets"), "flower,perfume", "Birthday Gifts", isNew: true, rating: 4.9, occ: new[] { Occ("birthday") }),
            P("Pink Smile Bloom Buddies", 79.00m, Cat("flowers"), "pink,flowers,bouquet", "Birthday Gifts", options: 2, rating: 4.9, reviews: 70, occ: new[] { Occ("birthday") }),
            P("Romantic 18 Red Roses Bouquet", 118.00m, Cat("flowers"), "red,roses,bouquet", "Birthday Gifts", bestSeller: true, rating: 5.0, occ: new[] { Occ("love-romance"), Occ("anniversary") }),

            // ---- Hat Box Flower Collection ----
            P("Vibrant Flowers Arrangement", 149.00m, Cat("flowers"), "colourful,flowers,arrangement", "Hat Box", rating: 4.8, occ: new[] { Occ("congratulations") }),
            P("Sunset Flowers Arrangement", 109.00m, Cat("flowers"), "orange,flowers", "Hat Box", oldPrice: 149.00m, rating: 4.7, occ: new[] { Occ("birthday") }),
            P("Luxury Mix Roses Box", 119.00m, Cat("flowers"), "roses,hatbox", "Hat Box", options: 2, rating: 5.0, occ: new[] { Occ("love-romance"), Occ("anniversary") }),
            P("Hydrangea Flower Box", 85.00m, Cat("flowers"), "hydrangea,blue", "Hat Box", rating: 4.8, occ: new[] { Occ("thank-you") }),
            P("Peach Flowers Beauty Box", 79.00m, Cat("flowers"), "peach,roses", "Hat Box", isNew: true, rating: 4.9, occ: new[] { Occ("anniversary") }),
            P("Vibrant Red & Pink Floral Box", 99.00m, Cat("flowers"), "red,pink,roses", "Hat Box", rating: 4.7, occ: new[] { Occ("love-romance") }),
            P("Elegant Peach Rose Box", 109.00m, Cat("flowers"), "peach,rose,box", "Hat Box", options: 2, rating: 4.9, occ: new[] { Occ("anniversary") }),
            P("Luxury Red Roses & Hydrangea", 79.00m, Cat("flowers"), "red,roses,hydrangea", "Hat Box", rating: 4.8, occ: new[] { Occ("love-romance") }),

            // ---- Combos – Double the Happiness ----
            P("Flowers & Cakes Combo", 129.00m, Cat("gift-sets"), "flowers,cake", "Combos", bestSeller: true, rating: 4.9, occ: new[] { Occ("birthday"), Occ("anniversary") }),
            P("Flowers & Chocolates Combo", 99.00m, Cat("gift-sets"), "flowers,chocolate", "Combos", rating: 4.8, occ: new[] { Occ("love-romance") }),
            P("Flowers & Perfume Combo", 159.00m, Cat("gift-sets"), "flowers,perfume", "Combos", isNew: true, rating: 4.7, occ: new[] { Occ("anniversary") }),
            P("Flowers & Wine Combo", 139.00m, Cat("wine-gifts"), "flowers,wine", "Combos", rating: 4.9, occ: new[] { Occ("congratulations") }),
            P("Flowers & Balloons Combo", 89.00m, Cat("gift-sets"), "flowers,balloons", "Combos", rating: 4.6, occ: new[] { Occ("birthday"), Occ("new-born") }),

            // ---- Flowers in Personalised Box ----
            P("Personalised Get Well Box", 89.00m, Cat("personalised"), "flowers,gift,box", "Personalised Box", options: 2, rating: 4.8, occ: new[] { Occ("get-well-soon") }),
            P("Personalised Best Wishes Box", 92.00m, Cat("personalised"), "flowers,giftbox,gold", "Personalised Box", isNew: true, rating: 4.9, occ: new[] { Occ("congratulations") }),
            P("Personalised Birthday Box", 95.00m, Cat("personalised"), "flowers,birthday,box", "Personalised Box", options: 3, rating: 5.0, occ: new[] { Occ("birthday") }),
            P("Personalised Graduation Box", 99.00m, Cat("personalised"), "flowers,graduation", "Personalised Box", rating: 4.7, occ: new[] { Occ("congratulations") }),
            P("Personalised Gift Box Deluxe", 120.00m, Cat("personalised"), "luxury,gift,box", "Personalised Box", options: 2, rating: 4.9, occ: new[] { Occ("anniversary") }),

            // ---- Fresh Flowers listing extras ----
            P("Purple Tulip Arrangement", 89.00m, Cat("flowers"), "purple,tulips", "Fresh Flowers", rating: 4.9, reviews: 126, occ: new[] { Occ("birthday") }),
            P("Elegant Peach Rose Bloom Arrangement", 92.00m, Cat("flowers"), "peach,roses,arrangement", "Fresh Flowers", isNew: true, rating: 4.9, occ: new[] { Occ("anniversary") }),
            P("Beloved Mixed Flowers Bouquet", 59.00m, Cat("flowers"), "mixed,flowers,bouquet", "Fresh Flowers", options: 2, rating: 4.8, occ: new[] { Occ("thank-you") }),
            P("Adorable Love Combo Arrangement", 89.00m, Cat("gift-sets"), "roses,teddy,bear", "Fresh Flowers", options: 3, rating: 5.0, occ: new[] { Occ("love-romance") }),
            P("Sunflower Sunshine Bouquet", 69.00m, Cat("flowers"), "sunflower,bouquet", "Fresh Flowers", bestSeller: true, rating: 4.9, occ: new[] { Occ("get-well-soon"), Occ("birthday") }),
            P("White Lily Serenity Bouquet", 82.00m, Cat("flowers"), "white,lily,bouquet", "Fresh Flowers", rating: 4.8, occ: new[] { Occ("condolence"), Occ("thank-you") }),
            P("Orchid Elegance Arrangement", 135.00m, Cat("flowers"), "orchid,arrangement", "Fresh Flowers", rating: 4.9, occ: new[] { Occ("grand-opening") }),
            P("99 Red Roses Grand Bouquet", 299.00m, Cat("flowers"), "99,red,roses", "Fresh Flowers", bestSeller: true, rating: 5.0, occ: new[] { Occ("love-romance"), Occ("wedding") }),

            // ---- Plants ----
            P("Money Plant in Ceramic Pot", 49.00m, Cat("plants"), "money,plant,pot", "Plants", rating: 4.8, occ: new[] { Occ("grand-opening"), Occ("congratulations") }),
            P("Monstera Deliciosa Plant", 65.00m, Cat("plants"), "monstera,plant", "Plants", isNew: true, rating: 4.9, occ: new[] { Occ("grand-opening") }),
            P("Table Top Succulent Trio", 39.00m, Cat("plants"), "succulent,plant", "Plants", options: 2, rating: 4.7, occ: new[] { Occ("thank-you") }),

            // ---- Condolence ----
            P("Condolence Flower Stand", 220.00m, Cat("condolence"), "white,funeral,flowers", "Condolence", rating: 4.9, occ: new[] { Occ("condolence") }),
            P("Serene White Sympathy Basket", 150.00m, Cat("condolence"), "white,sympathy,flowers", "Condolence", rating: 4.8, occ: new[] { Occ("condolence") }),

            // ---- Hampers & Wine ----
            P("Gourmet Wellness Hamper", 168.00m, Cat("hampers"), "gourmet,hamper,basket", "Hampers", rating: 4.8, occ: new[] { Occ("get-well-soon"), Occ("congratulations") }),
            P("Deluxe Red Wine Gift Set", 128.00m, Cat("wine-gifts"), "red,wine,gift", "Wine", oldPrice: 158.00m, rating: 4.9, occ: new[] { Occ("congratulations") }),
            P("Baby New Born Celebration Hamper", 145.00m, Cat("hampers"), "baby,gift,hamper", "Hampers", isNew: true, rating: 5.0, occ: new[] { Occ("new-born") }),
        };

        db.Products.AddRange(products);
        await db.SaveChangesAsync();

        // ---------------------------------------------------------------
        // A handful of reviews for the best sellers so ratings look real.
        // ---------------------------------------------------------------
        var reviewAuthors = new[] { "Wei Ling", "Rajesh K.", "Michelle T.", "Daniel Ong", "Priya S.", "Jason Lim", "Aisha B.", "Grace Wong" };
        var reviewComments = new[]
        {
            "Absolutely stunning arrangement, delivered right on time!",
            "The recipient loved it. Flowers were fresh and beautiful.",
            "Great quality and the packaging was gorgeous.",
            "Ordered for same-day delivery and it arrived within hours. Amazing!",
            "Even better than the photos. Will order again.",
            "Beautiful blooms that lasted over a week.",
        };

        var reviews = new List<Review>();
        foreach (var product in products.Where(p => p.IsBestSeller || p.Rating >= 4.9))
        {
            int count = random.Next(2, 5);
            for (int i = 0; i < count; i++)
            {
                reviews.Add(new Review
                {
                    ProductId = product.Id,
                    Author = reviewAuthors[random.Next(reviewAuthors.Length)],
                    Rating = random.Next(4, 6),
                    Comment = reviewComments[random.Next(reviewComments.Length)],
                    CreatedAt = DateTime.UtcNow.AddDays(-random.Next(1, 90))
                });
            }
        }
        db.Reviews.AddRange(reviews);
        await db.SaveChangesAsync();

        // ---------------------------------------------------------------
        // Sample orders spread across the last 30 days so the admin
        // analytics dashboard has meaningful data out of the box.
        // ---------------------------------------------------------------
        var buyerNames = new[] { "Wei Ling Tan", "Rajesh Kumar", "Michelle Teo", "Daniel Ong", "Priya Sharma", "Jason Lim", "Aisha Rahman", "Grace Wong", "Marcus Lee", "Sofia Fernandez", "Ethan Ng", "Chloe Goh" };
        var addresses = new[]
        {
            "12 Marina Boulevard, #14-01, Singapore 018982",
            "88 Orchard Road, #05-12, Singapore 238841",
            "5 Tampines Central 6, #09-33, Singapore 529482",
            "230 Victoria Street, #10-08, Singapore 188024",
            "1 Harbourfront Walk, #03-07, Singapore 098585",
            "50 Jurong Gateway Road, #12-04, Singapore 608549",
        };
        var giftNotes = new[]
        {
            "Happy Birthday! Wishing you all the best.",
            "Congratulations on your big day!",
            "Thinking of you — get well soon.",
            "With love and gratitude.",
            null, null,
        };

        // Delivered orders dominate; a few are in-flight or cancelled.
        var statusPool = new[]
        {
            OrderStatus.Delivered, OrderStatus.Delivered, OrderStatus.Delivered,
            OrderStatus.Delivered, OrderStatus.Confirmed, OrderStatus.Confirmed,
            OrderStatus.OutForDelivery, OrderStatus.Pending, OrderStatus.Cancelled,
        };

        var orders = new List<Order>();
        int orderCount = 55;
        for (int i = 0; i < orderCount; i++)
        {
            var createdAt = DateTime.UtcNow
                .AddDays(-random.Next(0, 30))
                .AddHours(-random.Next(0, 24))
                .AddMinutes(-random.Next(0, 60));

            var buyer = buyerNames[random.Next(buyerNames.Length)];
            var status = statusPool[random.Next(statusPool.Length)];

            var order = new Order
            {
                OrderNumber = $"FO-{createdAt:yyyyMMdd}-{random.Next(0x1000, 0xFFFF):X4}",
                CustomerName = buyer,
                CustomerEmail = buyer.Split(' ')[0].ToLowerInvariant() + "@example.com",
                CustomerPhone = $"+65 8{random.Next(1000000, 9999999)}",
                RecipientName = buyerNames[random.Next(buyerNames.Length)],
                DeliveryAddress = addresses[random.Next(addresses.Length)],
                RecipientPhone = $"+65 9{random.Next(1000000, 9999999)}",
                DeliveryDate = createdAt.Date.AddDays(random.Next(1, 4)),
                GiftMessage = giftNotes[random.Next(giftNotes.Length)],
                Status = status,
                // Cancelled orders were never paid / were refunded; the rest are paid.
                PaymentStatus = status == OrderStatus.Cancelled
                    ? PaymentStatus.Unpaid
                    : PaymentStatus.Paid,
                CreatedAt = createdAt,
            };

            // 1–3 distinct line items per order.
            var lineCount = random.Next(1, 4);
            var picked = products.OrderBy(_ => random.Next()).Take(lineCount).ToList();
            foreach (var product in picked)
            {
                var qty = random.Next(1, 4);
                order.Items.Add(new OrderItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    ImageUrl = product.ImageUrl,
                    UnitPrice = product.Price,
                    Quantity = qty,
                });
            }

            order.Subtotal = order.Items.Sum(x => x.LineTotal);
            order.DeliveryFee = order.Subtotal >= 80m ? 0m : 9.90m;
            order.Total = order.Subtotal + order.DeliveryFee;
            orders.Add(order);
        }

        db.Orders.AddRange(orders);
        await db.SaveChangesAsync();
    }

    // -------------------------------------------------------------------
    // Curated, royalty-free product photography (Unsplash).
    // Unsplash images are free to use commercially with no attribution
    // required (https://unsplash.com/license). The image shown is chosen by
    // matching keywords/name tokens against this priority-ordered table.
    // -------------------------------------------------------------------
    private const string ImgSize = "?auto=format&fit=crop&w=800&h=800&q=80";

    private static readonly (string Token, string PhotoId)[] ImageMap =
    {
        // Non-floral gift categories first (more specific tokens).
        ("cake",       "photo-1488477181946-6428a0291777"),
        ("ferrero",    "photo-1488477181946-6428a0291777"),
        ("chocolate",  "photo-1542601906990-b4d3fb773b09"),
        ("champagne",  "photo-1414235077428-338989a2e8c0"),
        ("wine",       "photo-1414235077428-338989a2e8c0"),
        ("fruit",      "photo-1513558161293-cdaf765ed2fd"),
        ("gourmet",    "photo-1513558161293-cdaf765ed2fd"),
        ("hamper",     "photo-1513558161293-cdaf765ed2fd"),
        ("basket",     "photo-1513558161293-cdaf765ed2fd"),
        ("baby",       "photo-1513558161293-cdaf765ed2fd"),
        ("balloon",    "photo-1530103862676-de8c9debad1d"),
        ("monstera",   "photo-1485955900006-10f4d324d411"),
        ("succulent",  "photo-1485955900006-10f4d324d411"),
        ("money",      "photo-1485955900006-10f4d324d411"),
        ("plant",      "photo-1485955900006-10f4d324d411"),
        ("perfume",    "photo-1592945403244-b3fbafd7f539"),
        // Flower types.
        ("tulip",      "photo-1490750967868-88aa4486c946"),
        ("sunflower",  "photo-1597848212624-a19eb35e2651"),
        ("orchid",     "photo-1566938064504-a379175168b2"),
        ("lily",       "photo-1587814177073-c10efb326f2a"),
        ("funeral",    "photo-1587814177073-c10efb326f2a"),
        ("sympathy",   "photo-1587814177073-c10efb326f2a"),
        ("hydrangea",  "photo-1526047932273-341f2a7631f9"),
        ("purple",     "photo-1468327768560-75b778cbb551"),
        ("peach",      "photo-1519378058457-4c29a0a2efac"),
        ("teddy",      "photo-1587556930799-8dca6fad6d41"),
        ("graduation", "photo-1455659817273-f96807779a8a"),
        ("red",        "photo-1518621736915-f3b1c41bfd00"),
        ("rose",       "photo-1587556930799-8dca6fad6d41"),
        ("pink",       "photo-1563241527-3004b7be0ffd"),
        ("colourful",  "photo-1508610048659-a06b669e3321"),
        ("mixed",      "photo-1508610048659-a06b669e3321"),
        ("box",        "photo-1591886960571-74d43a9d4166"),
        ("gift",       "photo-1591886960571-74d43a9d4166"),
        // Generic flower fallbacks.
        ("bloom",      "photo-1470509037663-253afd7f0f51"),
        ("flower",     "photo-1508610048659-a06b669e3321"),
    };

    private const string DefaultPhotoId = "photo-1508610048659-a06b669e3321";

    /// <summary>Selects a curated Unsplash product photo for the given text.</summary>
    public static string ImageFor(string text)
    {
        var lower = (text ?? string.Empty).ToLowerInvariant();
        foreach (var (token, photoId) in ImageMap)
        {
            if (lower.Contains(token))
                return $"https://images.unsplash.com/{photoId}{ImgSize}";
        }
        return $"https://images.unsplash.com/{DefaultPhotoId}{ImgSize}";
    }

    /// <summary>Replaces any legacy placeholder image URLs with curated photos.</summary>
    private static async Task BackfillImagesAsync(AppDbContext db)
    {
        var stale = await db.Products
            .Where(p => p.ImageUrl == null || p.ImageUrl.Contains("loremflickr"))
            .ToListAsync();

        if (stale.Count == 0) return;

        foreach (var product in stale)
            product.ImageUrl = ImageFor(product.Name);

        await db.SaveChangesAsync();
    }

    /// <summary>Converts a display name into a URL-friendly slug.</summary>
    public static string Slugify(string value)
    {
        var lower = value.ToLowerInvariant().Trim();
        var chars = lower.Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray();
        var slug = new string(chars);
        while (slug.Contains("--")) slug = slug.Replace("--", "-");
        return slug.Trim('-');
    }
}
