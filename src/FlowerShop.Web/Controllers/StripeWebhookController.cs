using FlowerShop.Web.Data;
using FlowerShop.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Stripe;
using Stripe.Checkout;

namespace FlowerShop.Web.Controllers;

/// <summary>
/// Receives Stripe webhook events. <c>checkout.session.completed</c> is the
/// authoritative signal that an order has been paid.
/// Configure the endpoint secret via <c>Stripe:WebhookSecret</c> and point your
/// Stripe webhook at <c>/api/stripe/webhook</c>.
/// </summary>
[ApiController]
[Route("api/stripe")]
public class StripeWebhookController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;
    private readonly ILogger<StripeWebhookController> _logger;

    public StripeWebhookController(AppDbContext db, IConfiguration config, ILogger<StripeWebhookController> logger)
    {
        _db = db;
        _config = config;
        _logger = logger;
    }

    [HttpPost("webhook")]
    public async Task<IActionResult> Webhook()
    {
        var json = await new StreamReader(HttpContext.Request.Body).ReadToEndAsync();
        var webhookSecret = _config["Stripe:WebhookSecret"];

        Event stripeEvent;
        try
        {
            stripeEvent = string.IsNullOrWhiteSpace(webhookSecret)
                ? EventUtility.ParseEvent(json) // no signature verification (dev only)
                : EventUtility.ConstructEvent(json, Request.Headers["Stripe-Signature"], webhookSecret);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not parse/verify Stripe webhook payload.");
            return BadRequest();
        }

        if (stripeEvent.Type == "checkout.session.completed")
        {
            if (stripeEvent.Data.Object is Session session)
                await MarkPaidAsync(session);
        }

        return Ok();
    }

    private async Task MarkPaidAsync(Session session)
    {
        var orderNumber = session.ClientReferenceId
            ?? (session.Metadata != null && session.Metadata.TryGetValue("order_number", out var n) ? n : null);
        if (string.IsNullOrWhiteSpace(orderNumber)) return;

        var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderNumber == orderNumber);
        if (order is null || order.PaymentStatus == PaymentStatus.Paid) return;

        order.PaymentStatus = PaymentStatus.Paid;
        order.Status = OrderStatus.Confirmed;
        order.PaymentIntentId = session.PaymentIntentId;
        await _db.SaveChangesAsync();

        _logger.LogInformation("Order {OrderNumber} marked paid via webhook.", orderNumber);
    }
}
