# 🌸 FlowersOnline

A gift & flower shop portal built with **ASP.NET Core 8** (Razor Pages storefront **+** a JSON **Web API**), **Entity Framework Core**, and a fully seeded product catalog. The design is inspired by popular Singapore flower-delivery sites such as [fnp.sg](https://www.fnp.sg/) and [fareastflora.com](https://www.fareastflora.com/).

> ⚠️ Demo project — no real payments are processed and product imagery is served from a placeholder image service.

---

## ✨ Features

**Storefront (Razor Pages)**
- Home page with hero banner, category shortcut circles, and curated collection rows (Birthday Gifts, Hat Box, Combos, Personalised Box)
- Mega-menu navigation (shop by type / collection / occasion)
- Product listing with sidebar filters (occasion, price), sorting, and pagination
- Product detail page with rating, reviews, related products, and a quantity stepper
- Session-based shopping cart with AJAX "add to cart" and a live header badge
- Checkout with delivery + purchaser details and validation, **Stripe card payments** (with a no-payment demo fallback), and an order confirmation page
- Fully responsive layout
- Real product photography (curated [Unsplash](https://unsplash.com/license) images, free for commercial use)

**Admin portal (`/Admin`)** — password-protected back office
- **Analytics dashboard**: KPI cards (revenue, orders, average order value, products, customers, units sold, low-stock) plus interactive charts (revenue trend, orders by status, revenue by category, top products) and a recent-orders feed — with **date-range filtering** (custom from/to or 7/30/90-day presets)
- **Catalog management**: create, edit and delete products (category, pricing, sale price, stock, rating, occasions); set the image by **uploading a file** or pasting a URL, both with a live preview
- **Order management**: browse orders, filter by status **and date range**, update fulfilment status, and **export the filtered list to CSV**

**Web API (`/api`)** — documented with Swagger at `/swagger` (Development)
| Method | Route | Description |
| ------ | ----- | ----------- |
| GET | `/api/categories` | List categories with product counts |
| GET | `/api/categories/{slug}` | Get a category |
| GET | `/api/products` | List/filter products (`category`, `occasion`, `collection`, `search`, `minPrice`, `maxPrice`, `sort`, `page`, `pageSize`) |
| GET | `/api/products/{id}` | Get a product by id |
| GET | `/api/products/by-slug/{slug}` | Get a product by slug |
| GET | `/api/cart` · POST `/api/cart/add` · `/api/cart/update` · `/api/cart/remove/{id}` · `/api/cart/clear` | Session cart |
| POST | `/api/orders` | Create an order |
| GET | `/api/orders/{orderNumber}` | Retrieve an order |
| GET | `/api/analytics` | Aggregated store metrics (`from`/`to` dates or `days` optional) |

**Seed data** — on first run the database is created and populated with **10 categories**, **10 occasions**, **40+ products** across every collection, reviews for the best sellers, and **~55 sample orders** spread over the last 30 days so the analytics dashboard has data immediately.

---

## 🧱 Tech stack

- ASP.NET Core 8 (Razor Pages + MVC Controllers for the API)
- Entity Framework Core 8 with **SQLite** (zero-config local dev; swappable for a hosted DB)
- Swashbuckle (Swagger / OpenAPI)
- Bootstrap grid + a custom theme (`wwwroot/css/site.css`)

---

## 🚀 Running locally

Prerequisites: [.NET SDK 8.0](https://dotnet.microsoft.com/download/dotnet/8.0)

```bash
cd src/FlowerShop.Web
dotnet run
```

Then open the URL printed in the console (e.g. `http://localhost:5212`).
The SQLite database (`flowershop.db`) is created and seeded automatically on first run.

- Storefront: `/`
- API docs (Swagger): `/swagger`

### Project layout

```
FlowersOnline/
├─ Dockerfile                # Container build (Azure + Heroku)
├─ heroku.yml                # Heroku container manifest
├─ global.json               # Pins the .NET 8 SDK
├─ .github/workflows/ci.yml  # Build CI
└─ src/FlowerShop.Web/
   ├─ Controllers/           # Web API (Products, Categories, Cart, Orders)
   ├─ Data/                  # AppDbContext + DbSeeder
   ├─ Models/                # Entities + DTOs
   ├─ Services/              # Session-based CartService
   ├─ ViewComponents/        # Mega-menu nav + cart badge
   ├─ Pages/                 # Razor Pages storefront
   ├─ Migrations/            # EF Core migrations
   └─ wwwroot/               # CSS / JS / assets
```

---

## 🔐 Admin portal

Visit **`/Admin`** (linked from the site footer as *Admin Portal*).

- **Demo password:** `admin123`
- Override it with the `Admin:Password` configuration key, e.g.
  ```bash
  export Admin__Password="a-strong-secret"
  ```
- Auth is a lightweight session gate suited to a demo. For production, replace it with [ASP.NET Core Identity](https://learn.microsoft.com/aspnet/core/security/authentication/identity).

The portal provides the analytics dashboard, product catalog CRUD, and order status management described above.

---

## 🖼️ Product images

Product photos are curated [Unsplash](https://unsplash.com/license) images (free for commercial use, no attribution required), selected automatically from the product name/keywords. From the admin **Edit product** screen you can override any product's image by **uploading a file** (JPG/PNG/WEBP/GIF, max 5 MB — saved to `wwwroot/uploads/products/`) or by pasting an **image URL**; both show a live preview. Leaving both blank auto-picks a matching stock photo.

> On platforms with an ephemeral filesystem (Heroku, Azure App Service without persistent storage) uploaded files are lost on restart. For durable uploads, mount persistent storage or switch to blob storage (e.g. Azure Blob Storage / S3).

---

## 💳 Payments (Stripe)

Checkout uses **[Stripe Checkout](https://stripe.com/docs/payments/checkout)** (Stripe-hosted payment page). Payments are **optional**: with no keys configured the checkout falls back to a no-payment demo confirmation, so the app runs out of the box.

**Enable card payments** by supplying your Stripe keys (from the [Stripe Dashboard](https://dashboard.stripe.com/test/apikeys)) via configuration or environment variables:

```bash
export Stripe__SecretKey="sk_test_..."
export Stripe__PublishableKey="pk_test_..."
export Stripe__WebhookSecret="whsec_..."   # optional but recommended
```

Flow when enabled:
1. The customer submits the checkout form → a **pending** order is created.
2. They're redirected to Stripe's hosted payment page (SGD line items built from the cart + delivery fee).
3. On success Stripe returns to `/Checkout/Success`, which **verifies** the session was paid before confirming the order; on cancel they land on `/Checkout/Cancelled` (the pending order is kept so they can retry).
4. A webhook at **`POST /api/stripe/webhook`** (event `checkout.session.completed`) is the authoritative confirmation. Register it in Stripe and set `Stripe:WebhookSecret`. Test locally with the [Stripe CLI](https://stripe.com/docs/stripe-cli):
   ```bash
   stripe listen --forward-to localhost:5212/api/stripe/webhook
   ```

Use Stripe's test card `4242 4242 4242 4242`, any future expiry and any CVC. Payment status (Unpaid / Paid / Refunded) is shown on the order confirmation and throughout the admin Orders page and CSV export.

---

## 🗄️ Database configuration

The connection string is read from `ConnectionStrings:DefaultConnection` (defaults to a local SQLite file). Override it per environment, e.g.:

```bash
export ConnectionStrings__DefaultConnection="Data Source=/home/data/flowershop.db"
```

> **Note on hosted platforms:** Azure App Service and Heroku have an *ephemeral* filesystem, so a SQLite file resets on restart. Because the app **re-seeds automatically**, the demo still works perfectly. For durable data, point the connection string at a mounted volume, or switch the provider to SQL Server / PostgreSQL in `Program.cs` (`UseSqlServer` / `UseNpgsql`) and regenerate migrations.

---

## ☁️ Deployment

A multi-stage `Dockerfile` is included and works on both platforms. It binds to the `$PORT` provided by the host.

### Option A — Azure

**Azure App Service (container):**
```bash
# Build & push to Azure Container Registry
az acr build --registry <myregistry> --image flowersonline:latest .

# Create/point a Web App at the image
az webapp create --resource-group <rg> --plan <plan> \
  --name <app-name> --deployment-container-image-name <myregistry>.azurecr.io/flowersonline:latest
az webapp config appsettings set -g <rg> -n <app-name> --settings WEBSITES_PORT=8080
```

**Azure App Service (no container)** — deploy the framework build directly:
```bash
dotnet publish src/FlowerShop.Web -c Release -o ./publish
# then: zip deploy ./publish, or use the Azure/VS Code deploy tooling / GitHub Actions
```

### Option B — Heroku (container stack)

```bash
heroku create <your-app>
heroku stack:set container -a <your-app>
git push heroku main        # builds using Dockerfile + heroku.yml
heroku open -a <your-app>
```

`heroku.yml` builds from the `Dockerfile` and starts the web process bound to Heroku's dynamic `$PORT`.

---

## 🧪 Handy API examples

```bash
# List roses, cheapest first
curl "http://localhost:5212/api/products?search=Rose&sort=price-asc"

# Place an order
curl -X POST http://localhost:5212/api/orders \
  -H "Content-Type: application/json" \
  -d '{
        "customerName":"Ada Lovelace","customerEmail":"ada@example.com",
        "recipientName":"Grace","deliveryAddress":"1 Science Park Dr, S118240",
        "deliveryDate":"2026-08-20T00:00:00",
        "items":[{"productId":1,"quantity":1}]
      }'
```
