using Domain.Enums;

namespace Domain.Entities.Loyalty;

/// <summary>
/// One line of the points ledger (contract M5 §1.6), written by <c>ILoyaltyLedger</c> only. Append-only:
/// <c>LoyaltyLedgerGuardInterceptor</c> lets nothing change but settling a pending entry once
/// (<see cref="Status"/>, <see cref="BalanceAfter"/> and <see cref="SettledAt"/>).
/// </summary>
public class LoyaltyLedgerEntry
{
    public const int SourceNumberMaxLength = 30;
    public const int NoteMaxLength = 300;
    public const int CreatedByNameMaxLength = 200;

    public long Id { get; set; }

    public int WalletId { get; set; }
    public LoyaltyWallet Wallet { get; set; } = null!;

    public LoyaltyReason Reason { get; set; }

    /// <summary>Signed: earned is positive, spent is negative; never zero.</summary>
    public int Points { get; set; }

    public LoyaltyEntryStatus Status { get; set; }

    /// <summary>The wallet's balance after it; null unless <see cref="LoyaltyEntryStatus.Posted"/>.</summary>
    public int? BalanceAfter { get; set; }

    /// <summary>The other side of a transfer.</summary>
    public int? CounterpartWalletId { get; set; }
    public LoyaltyWallet? CounterpartWallet { get; set; }

    /// <summary>The document's kind; null for the opening balance.</summary>
    public DocumentType? SourceType { get; set; }

    /// <summary>The document's id; null for the opening balance.</summary>
    public int? SourceId { get; set; }

    /// <summary>The document's number as printed; the entry number or «—» for the opening balance.</summary>
    public string SourceNumber { get; set; } = string.Empty;

    public string? Note { get; set; }

    /// <summary>When it was written (UTC).</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>When it was posted or cancelled (UTC); null while pending. The wallet's history is in this order.</summary>
    public DateTime? SettledAt { get; set; }

    /// <summary>The user who made it, from the token; null when the system did.</summary>
    public string? CreatedByUserId { get; set; }

    /// <summary>That user's name when it happened.</summary>
    public string? CreatedByName { get; set; }
}
