using Application.DTOs.Loyalty;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Loyalty;
using Domain.Common;
using Domain.Entities.Loyalty;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Infrastructure.Services.Loyalty;

/// <inheritdoc cref="ILoyaltyLedger" />
public sealed class LoyaltyLedger(AppDbContext context, ICurrentUserService currentUser, TimeProvider clock) : ILoyaltyLedger
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<LoyaltyEntryResult>>> ApplyAsync(LoyaltyBatch batch, CancellationToken cancellationToken = default)
    {
        EnsureValid(batch);
        if (context.Database.CurrentTransaction is null)
            throw new InvalidOperationException("ILoyaltyLedger runs inside the caller's transaction (M5 §1.7).");

        var walletIds = batch.Lines.Select(l => l.WalletId).Distinct().ToList();
        var wallets = await context.LoyaltyWallets
            .Where(w => walletIds.Contains(w.Id))
            .ToDictionaryAsync(w => w.Id, cancellationToken);
        if (wallets.Count != walletIds.Count)
            throw new InvalidOperationException(
                $"Unknown loyalty wallet: {string.Join(", ", walletIds.Where(id => !wallets.ContainsKey(id)))}.");

        // Every line is checked before anything is written, so a refused batch leaves nothing changed.
        var run = LoyaltyBalances.Run(batch.Lines, wallets.ToDictionary(w => w.Key, w => w.Value.Points));
        if (run.Shortage is { } shortage)
        {
            var owner = await context.LoyaltyWallets
                .Where(w => w.Id == shortage.WalletId)
                .Select(w => w.Customer != null ? w.Customer.User.FullName : w.Plumber!.Name)
                .FirstAsync(cancellationToken);
            return Result<IReadOnlyList<LoyaltyEntryResult>>.FailureKey(
                "Loyalty.InsufficientPoints", HttpStatusCode.Conflict, owner, shortage.Available);
        }

        var userId = currentUser.UserId;
        var userName = userId is null
            ? null
            : await context.Users.Where(u => u.Id == userId).Select(u => u.FullName).FirstOrDefaultAsync(cancellationToken);
        var now = clock.GetUtcNow().UtcDateTime;

        foreach (var (line, result) in batch.Lines.Zip(run.Results))
        {
            wallets[line.WalletId].Points = result.BalanceAfter;
            context.LoyaltyLedgerEntries.Add(new LoyaltyLedgerEntry
            {
                WalletId = line.WalletId,
                Reason = line.Reason,
                Points = line.Points,
                Status = LoyaltyEntryStatus.Posted,
                BalanceAfter = result.BalanceAfter,
                CounterpartWalletId = line.CounterpartWalletId,
                SourceType = batch.SourceType,
                SourceId = batch.SourceId,
                SourceNumber = batch.SourceNumber,
                Note = line.Note,
                CreatedAt = now,
                SettledAt = now,
                CreatedByUserId = userId,
                CreatedByName = userName
            });
        }

        await context.SaveChangesAsync(cancellationToken);
        return Result<IReadOnlyList<LoyaltyEntryResult>>.Success(run.Results);
    }

    private static void EnsureValid(LoyaltyBatch batch)
    {
        ArgumentNullException.ThrowIfNull(batch);
        ArgumentException.ThrowIfNullOrWhiteSpace(batch.SourceNumber);
        if (batch.SourceNumber.Length > LoyaltyLedgerEntry.SourceNumberMaxLength)
            throw new ArgumentException($"A source number has at most {LoyaltyLedgerEntry.SourceNumberMaxLength} characters.", nameof(batch));
        if (batch.Lines is not { Count: > 0 })
            throw new ArgumentException("A points batch needs at least one line.", nameof(batch));
        if (batch.Lines.Any(l => l.Points == 0))
            throw new ArgumentException("A points entry can't be zero.", nameof(batch));
        if (batch.Lines.Any(l => l.Note?.Length > LoyaltyLedgerEntry.NoteMaxLength))
            throw new ArgumentException($"A note has at most {LoyaltyLedgerEntry.NoteMaxLength} characters.", nameof(batch));
    }
}
