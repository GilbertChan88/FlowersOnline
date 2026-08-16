using FlowerShop.Web.Data;
using FlowerShop.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Web.Controllers;

/// <summary>API for placing and retrieving orders.</summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class OrdersController : ControllerBase
{
    private readonly AppDbContext _db;
    public OrdersController(AppDbContext db) => _db = db;

    [HttpGet("{orderNumber}")]
    public async Task<ActionResult<Order>> Get(string orderNumber)
    {
        var order = await _db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber);

        return order is null ? NotFound() : Ok(order);
    }

    /// <summary>Create an order directly from a supplied list of items.</summary>
    [HttpPost]
    public async Task<ActionResult<Order>> Create([FromBody] CreateOrderRequest request)
    {
        if (request.Items is null || request.Items.Count == 0)
            return BadRequest("An order must contain at least one item.");

        var productIds = request.Items.Select(i => i.ProductId).ToList();
        var products = await _db.Products
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id);

        var order = new Order
        {
            OrderNumber = GenerateOrderNumber(),
            CustomerName = request.CustomerName,
            CustomerEmail = request.CustomerEmail,
            CustomerPhone = request.CustomerPhone,
            RecipientName = request.RecipientName,
            DeliveryAddress = request.DeliveryAddress,
            RecipientPhone = request.RecipientPhone,
            DeliveryDate = request.DeliveryDate,
            GiftMessage = request.GiftMessage,
        };

        foreach (var line in request.Items)
        {
            if (!products.TryGetValue(line.ProductId, out var product)) continue;
            var qty = Math.Max(1, line.Quantity);
            order.Items.Add(new OrderItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                ImageUrl = product.ImageUrl,
                UnitPrice = product.Price,
                Quantity = qty
            });
        }

        if (order.Items.Count == 0)
            return BadRequest("None of the supplied products could be found.");

        order.Subtotal = order.Items.Sum(i => i.LineTotal);
        order.DeliveryFee = order.Subtotal >= 80m ? 0m : 9.90m;
        order.Total = order.Subtotal + order.DeliveryFee;

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(Get), new { orderNumber = order.OrderNumber }, order);
    }

    internal static string GenerateOrderNumber() =>
        $"FO-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..4].ToUpperInvariant()}";
}
