using FlowerShop.Web.Models;
using Stripe;
using Stripe.Checkout;

namespace FlowerShop.Web.Services;

public interface IPaymentService
{
    /// <summary>True when a Stripe secret key is configured.</summary>
    bool IsEnabled { get; }

    /// <summary>Publishable key (safe to expose to the browser), if configured.</summary>
    string? PublishableKey { get; }

    /// <summary>Creates a Stripe Checkout Session for the order and returns its hosted URL.</summary>
    Task<string> CreateCheckoutUrlAsync(Order order, string successUrl, string cancelUrl);

    /// <summary>Looks up a Checkout Session and reports whether it was paid.</summary>
    Task<PaymentResult> GetSessionResultAsync(string sessionId);
}

public record PaymentResult(bool Paid, string? PaymentIntentId, string? CustomerEmail);

/// <summary>
/// Thin wrapper over Stripe Checkout. When no secret key is configured the
/// service reports <see cref="IsEnabled"/> = false and the checkout flow falls
/// back to a no-payment demo confirmation.
/// </summary>
public class PaymentService : IPaymentService
{
    private readonly string? _secretKey;

    public PaymentService(IConfiguration config)
    {
        _secretKey = config["Stripe:SecretKey"];
        PublishableKey = config["Stripe:PublishableKey"];

        if (IsEnabled)
            StripeConfiguration.ApiKey = _secretKey;
    }

    public bool IsEnabled => !string.IsNullOrWhiteSpace(_secretKey);
    public string? PublishableKey { get; }

    public async Task<string> CreateCheckoutUrlAsync(Order order, string successUrl, string cancelUrl)
    {
        if (!IsEnabled)
            throw new InvalidOperationException("Stripe is not configured.");

        var lineItems = order.Items.Select(item => new SessionLineItemOptions
        {
            Quantity = item.Quantity,
            PriceData = new SessionLineItemPriceDataOptions
            {
                Currency = "sgd",
                UnitAmount = ToCents(item.UnitPrice),
                ProductData = new SessionLineItemPriceDataProductDataOptions
                {
                    Name = item.ProductName,
                    Images = string.IsNullOrWhiteSpace(item.ImageUrl) ? null : new List<string> { item.ImageUrl }
                }
            }
        }).ToList();

        if (order.DeliveryFee > 0)
        {
            lineItems.Add(new SessionLineItemOptions
            {
                Quantity = 1,
                PriceData = new SessionLineItemPriceDataOptions
                {
                    Currency = "sgd",
                    UnitAmount = ToCents(order.DeliveryFee),
                    ProductData = new SessionLineItemPriceDataProductDataOptions { Name = "Delivery" }
                }
            });
        }

        var options = new SessionCreateOptions
        {
            Mode = "payment",
            LineItems = lineItems,
            CustomerEmail = order.CustomerEmail,
            SuccessUrl = successUrl,
            CancelUrl = cancelUrl,
            ClientReferenceId = order.OrderNumber,
            Metadata = new Dictionary<string, string> { ["order_number"] = order.OrderNumber }
        };

        var session = await new SessionService().CreateAsync(options);
        order.StripeSessionId = session.Id;
        return session.Url;
    }

    public async Task<PaymentResult> GetSessionResultAsync(string sessionId)
    {
        if (!IsEnabled)
            return new PaymentResult(false, null, null);

        var session = await new SessionService().GetAsync(sessionId);
        var paid = string.Equals(session.PaymentStatus, "paid", StringComparison.OrdinalIgnoreCase);
        return new PaymentResult(paid, session.PaymentIntentId, session.CustomerEmail);
    }

    /// <summary>Converts a decimal amount to the smallest currency unit (cents).</summary>
    private static long ToCents(decimal amount) => (long)Math.Round(amount * 100m, MidpointRounding.AwayFromZero);
}
