using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FlowerShop.Web.Models;

public enum OrderStatus
{
    Pending = 0,
    Confirmed = 1,
    OutForDelivery = 2,
    Delivered = 3,
    Cancelled = 4
}

public enum PaymentStatus
{
    Unpaid = 0,
    Paid = 1,
    Refunded = 2
}

/// <summary>A placed order together with its delivery details and line items.</summary>
public class Order
{
    public int Id { get; set; }

    /// <summary>Human-friendly reference e.g. "FO-20260816-A1B2".</summary>
    [Required, MaxLength(40)]
    public string OrderNumber { get; set; } = string.Empty;

    // --- Recipient / delivery details ---
    [Required, MaxLength(120)]
    public string RecipientName { get; set; } = string.Empty;

    [Required, MaxLength(300)]
    public string DeliveryAddress { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? RecipientPhone { get; set; }

    public DateTime DeliveryDate { get; set; }

    [MaxLength(500)]
    public string? GiftMessage { get; set; }

    // --- Purchaser details ---
    [Required, MaxLength(120)]
    public string CustomerName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(160)]
    public string CustomerEmail { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? CustomerPhone { get; set; }

    // --- Money ---
    [Column(TypeName = "decimal(10,2)")]
    public decimal Subtotal { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal DeliveryFee { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal Total { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    // --- Payment (Stripe) ---
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;

    /// <summary>Stripe Checkout Session id associated with this order.</summary>
    [MaxLength(120)]
    public string? StripeSessionId { get; set; }

    /// <summary>Stripe PaymentIntent id captured once payment completes.</summary>
    [MaxLength(120)]
    public string? PaymentIntentId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
}
