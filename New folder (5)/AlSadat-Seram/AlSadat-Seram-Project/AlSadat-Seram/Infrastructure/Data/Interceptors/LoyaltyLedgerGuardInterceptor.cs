using Domain.Entities.Loyalty;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Infrastructure.Data.Interceptors;

/// <summary>
/// The points ledger is append-only (contract M5 §1.6): a saved <see cref="LoyaltyLedgerEntry"/> is never
/// deleted or changed, except settling a pending one once (<c>Pending</c> → <c>Posted</c> or
/// <c>Cancelled</c>, with its balance and time). Any save that does more throws, so the request ends in a
/// 500 and the caller's transaction rolls back. <c>ExecuteUpdate</c>/<c>ExecuteDelete</c> bypass interceptors.
/// </summary>
public sealed class LoyaltyLedgerGuardInterceptor : SaveChangesInterceptor
{
    private static readonly HashSet<string> SettlingColumns =
    [
        nameof(LoyaltyLedgerEntry.Status), nameof(LoyaltyLedgerEntry.BalanceAfter), nameof(LoyaltyLedgerEntry.SettledAt)
    ];

    /// <inheritdoc />
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        if (eventData.Context is { } context)
            EnsureAppendOnly(context);
        return result;
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is { } context)
            EnsureAppendOnly(context);
        return ValueTask.FromResult(result);
    }

    private static void EnsureAppendOnly(DbContext context)
    {
        var changed = context.ChangeTracker.Entries<LoyaltyLedgerEntry>()
            .Where(e => e.State is EntityState.Deleted || (e.State is EntityState.Modified && !IsSettling(e)))
            .Select(e => e.Entity.Id)
            .ToList();

        if (changed.Count > 0)
            throw new InvalidOperationException(
                $"Points entries are append-only (M5 §1.6): id {string.Join(", ", changed)}. Add an entry the other way instead.");
    }

    private static bool IsSettling(EntityEntry<LoyaltyLedgerEntry> entry)
        => entry.Property(e => e.Status).OriginalValue == LoyaltyEntryStatus.Pending
            && entry.Entity.Status != LoyaltyEntryStatus.Pending
            && entry.Properties.Where(p => p.IsModified).All(p => SettlingColumns.Contains(p.Metadata.Name));
}
