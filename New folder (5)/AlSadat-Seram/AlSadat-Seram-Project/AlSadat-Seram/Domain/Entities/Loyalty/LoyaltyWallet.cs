using System.ComponentModel.DataAnnotations;

namespace Domain.Entities.Loyalty;

/// <summary>
/// The points of one customer or one plumber (contract M5 §1.6, D11): exactly one owner is set, and the
/// balance never goes below zero (both checked by the database). Only <c>ILoyaltyLedger</c> changes
/// <see cref="Points"/>, and it always equals the sum of the wallet's posted entries.
/// </summary>
public class LoyaltyWallet
{
    public int Id { get; set; }

    public int? CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public int? PlumberId { get; set; }
    public Plumber? Plumber { get; set; }

    /// <summary>The balance, whole points.</summary>
    public int Points { get; set; }

    /// <summary>Two documents moving the same wallet at once: the second gets 409 (D33).</summary>
    [Timestamp]
    public byte[] RowVersion { get; set; } = [];
}
