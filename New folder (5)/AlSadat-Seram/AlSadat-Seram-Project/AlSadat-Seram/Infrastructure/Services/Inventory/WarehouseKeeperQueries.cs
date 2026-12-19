using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Inventory;

/// <summary>Who keeps a warehouse (D150).</summary>
internal static class WarehouseKeeperQueries
{
    /// <summary>True when the user is one of the warehouse's keepers.</summary>
    public static Task<bool> KeepsAsync(this IQueryable<WarehouseKeeper> keepers, int warehouseId, string userId, CancellationToken cancellationToken)
        => keepers.AnyAsync(k => k.WarehouseId == warehouseId && k.UserId == userId, cancellationToken);

    /// <summary>The ids of the warehouse's keepers; empty when it has none.</summary>
    public static async Task<IReadOnlyList<string>> OfAsync(this IQueryable<WarehouseKeeper> keepers, int warehouseId, CancellationToken cancellationToken)
        => await keepers.Where(k => k.WarehouseId == warehouseId).Select(k => k.UserId).ToListAsync(cancellationToken);
}
