using Domain.Common;
using Domain.Entities.Commonitems;
using Domain.Entities.Loyalty;
using Domain.Entities.Users;
using Domain.Enums;

namespace Domain.Entities;

/// <summary>
/// A customer: distributor, agent or merchant (contract M5 §1.2, D153). The name, phone, city, address and
/// status live on <see cref="User"/> only (D158); the balance comes from the posted lines of
/// <see cref="AccountId"/> and is never stored here. Not <see cref="AuditedAttribute"/>: the service logs one
/// event for both tables.
/// </summary>
public class Customer : BaseEntity, IAuditedEntity
{
    /// <summary>The customer's login; one customer per user.</summary>
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    /// <summary>The customer's own account under «العملاء».</summary>
    public int AccountId { get; set; }

    /// <summary>Their points; created with the customer.</summary>
    public LoyaltyWallet Wallet { get; set; } = null!;

    public CustomerType Type { get; set; }

    /// <summary>Percent, 0–100. Null = the general discount, 0 = no discount (D158).</summary>
    public decimal? FirstDiscount { get; set; }

    /// <inheritdoc cref="FirstDiscount" />
    public decimal? SecondDiscount { get; set; }

    /// <inheritdoc cref="FirstDiscount" />
    public decimal? ThirdDiscount { get; set; }

    /// <inheritdoc />
    public string? CreatedBy { get; set; }

    /// <inheritdoc />
    public DateTime CreatedAt { get; set; }

    /// <inheritdoc />
    public string? UpdatedBy { get; set; }

    /// <inheritdoc />
    public DateTime? UpdatedAt { get; set; }
}
