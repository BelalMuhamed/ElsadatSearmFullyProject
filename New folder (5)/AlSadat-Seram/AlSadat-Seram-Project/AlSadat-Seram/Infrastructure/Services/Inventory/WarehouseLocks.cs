using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Inventory;

/// <summary>
/// Locks on warehouse rows, held until the caller's transaction ends (D135). Every movement takes the
/// shared lock, so movements never wait for each other; starting or closing a count and deactivating a
/// warehouse take the exclusive one before reading anything, so they wait for the running movements and
/// later movements see the new status. Explicit hints, as the database reads row versions (RCSI) otherwise.
/// Rows are locked in id order, so two callers can't hold each other's.
/// </summary>
internal static class WarehouseLocks
{
    /// <summary>For a movement: keeps the warehouses' status as it is until the transaction ends.</summary>
    public static async Task SharedAsync(AppDbContext context, IEnumerable<int> warehouseIds, CancellationToken cancellationToken)
    {
        EnsureTransaction(context);
        foreach (var id in warehouseIds.Distinct().Order())
        {
            await context.Database
                .SqlQuery<int>($"SELECT [Id] AS [Value] FROM [dbo].[Warehouses] WITH (HOLDLOCK, ROWLOCK) WHERE [Id] = {id}")
                .ToListAsync(cancellationToken);
        }
    }

    /// <summary>For changing a warehouse's status: waits for its running movements and blocks new ones.</summary>
    public static async Task ExclusiveAsync(AppDbContext context, IEnumerable<int> warehouseIds, CancellationToken cancellationToken)
    {
        EnsureTransaction(context);
        foreach (var id in warehouseIds.Distinct().Order())
        {
            await context.Database
                .SqlQuery<int>($"SELECT [Id] AS [Value] FROM [dbo].[Warehouses] WITH (XLOCK, HOLDLOCK, ROWLOCK) WHERE [Id] = {id}")
                .ToListAsync(cancellationToken);
        }
    }

    private static void EnsureTransaction(AppDbContext context)
    {
        if (context.Database.CurrentTransaction is null)
            throw new InvalidOperationException("A warehouse lock needs an open transaction (D135).");
    }
}
