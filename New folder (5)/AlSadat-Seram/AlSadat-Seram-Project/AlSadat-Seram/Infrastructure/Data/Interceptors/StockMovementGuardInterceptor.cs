using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Infrastructure.Data.Interceptors;

/// <summary>
/// The stock ledger is append-only (contract M4 §1.6): a saved <see cref="StockMovement"/> is never
/// changed or deleted, from any service. A cancelled document adds movements the other way instead.
/// Any save that tries throws, so the request ends in a 500 and the caller's transaction rolls back.
/// <c>ExecuteUpdate</c>/<c>ExecuteDelete</c> bypass interceptors.
/// </summary>
public sealed class StockMovementGuardInterceptor : SaveChangesInterceptor
{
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
        var changed = context.ChangeTracker.Entries<StockMovement>()
            .Where(e => e.State is EntityState.Modified or EntityState.Deleted)
            .Select(e => e.Entity.Id)
            .ToList();

        if (changed.Count > 0)
            throw new InvalidOperationException(
                $"Stock movements are append-only (M4 §1.6): id {string.Join(", ", changed)}. Add a cancellation movement instead.");
    }
}
