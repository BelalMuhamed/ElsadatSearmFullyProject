using Application.DTOs.Loyalty;
using Domain.Common;

namespace Application.Services.contract.Loyalty;

/// <summary>
/// The only writer of <c>LoyaltyWallets.Points</c> (contract M5 §1.7): every change writes its
/// <c>LoyaltyLedgerEntries</c> row. It runs inside the caller's transaction (the one that saves the
/// document) and never commits. Pending entries come with M12.
/// </summary>
public interface ILoyaltyLedger
{
    /// <summary>Applies <paramref name="batch"/> line by line, as posted entries dated now.</summary>
    /// <param name="batch">The document's points.</param>
    /// <param name="cancellationToken">Cancels the database calls.</param>
    /// <returns>
    /// One result per line, or 409 <c>Loyalty.InsufficientPoints</c> with the owner's name and what they
    /// have. Nothing is saved on a failure.
    /// </returns>
    /// <exception cref="ArgumentException">An empty batch, zero points, a missing or too long source number, or a too long note.</exception>
    /// <exception cref="InvalidOperationException">No transaction is open, or a wallet doesn't exist.</exception>
    /// <remarks>A stale wallet ends in <c>DbUpdateConcurrencyException</c> → 409 (D33).</remarks>
    Task<Result<IReadOnlyList<LoyaltyEntryResult>>> ApplyAsync(LoyaltyBatch batch, CancellationToken cancellationToken = default);
}
