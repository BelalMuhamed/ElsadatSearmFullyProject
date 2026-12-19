using Application.Services.contract.CurrentUserService;
using Domain.Common;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Inventory;

/// <summary>Who keeps a warehouse (D150).</summary>
internal static class WarehouseKeeperQueries
{
    /// <summary>True when the user is one of the warehouse's keepers.</summary>
    public static Task<bool> KeepsAsync(this IQueryable<WarehouseKeeper> keepers, int warehouseId, string userId, CancellationToken cancellationToken)
        => keepers.AnyAsync(k => k.WarehouseId == warehouseId && k.UserId == userId, cancellationToken);

    /// <summary>True when the signed-in user may start, fill in or cancel the warehouse's count: a keeper of it, or a counts approver (D151).</summary>
    public static async Task<bool> MayCountAsync(
        this IQueryable<WarehouseKeeper> keepers, int warehouseId, ICurrentUserService currentUser, CancellationToken cancellationToken)
        => currentUser.HasPermission(InventoryPermissions.StockCountsApprove)
            || (currentUser.UserId is { } userId && await keepers.KeepsAsync(warehouseId, userId, cancellationToken));

    /// <summary>The ids of the warehouse's keepers; empty when it has none.</summary>
    public static async Task<IReadOnlyList<string>> OfAsync(this IQueryable<WarehouseKeeper> keepers, int warehouseId, CancellationToken cancellationToken)
        => await keepers.Where(k => k.WarehouseId == warehouseId).Select(k => k.UserId).ToListAsync(cancellationToken);
}
