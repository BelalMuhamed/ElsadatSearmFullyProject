using Domain.Enums;

namespace Application.DTOs.Loyalty;

/// <summary>One change of a wallet for <c>ILoyaltyLedger.ApplyAsync</c>.</summary>
/// <param name="WalletId">The wallet whose balance moves.</param>
/// <param name="Reason">Why it moves.</param>
/// <param name="Points">Signed: earned is positive, spent is negative; never zero.</param>
/// <param name="CounterpartWalletId">The other side of a transfer.</param>
/// <param name="Note">Free text, up to 300 characters.</param>
public sealed record LoyaltyLine(
    int WalletId,
    LoyaltyReason Reason,
    int Points,
    int? CounterpartWalletId = null,
    string? Note = null);

/// <summary>The points of one document, applied in order.</summary>
/// <param name="SourceType">The document's kind; null for the opening balance.</param>
/// <param name="SourceId">The document's id; null for the opening balance.</param>
/// <param name="SourceNumber">The document's printed number; the entry number or «—» for the opening balance.</param>
/// <param name="Lines">At least one line; two lines on the same wallet apply one after the other.</param>
public sealed record LoyaltyBatch(
    DocumentType? SourceType,
    int? SourceId,
    string SourceNumber,
    IReadOnlyList<LoyaltyLine> Lines);

/// <summary>What one line did, in the batch's order.</summary>
/// <param name="WalletId">The wallet.</param>
/// <param name="BalanceAfter">Its balance after the line.</param>
public sealed record LoyaltyEntryResult(int WalletId, int BalanceAfter);
