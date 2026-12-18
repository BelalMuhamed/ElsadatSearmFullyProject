using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Inventory;

/// <summary>Why something is refused: the message key and its arguments.</summary>
internal sealed record Refusal(string Key, object[] Args);

/// <summary>The one place that decides whether a warehouse can move stock (contract M4 §1.7, D127).</summary>
internal static class WarehouseRefusals
{
    /// <summary>Null when the warehouse is active.</summary>
    /// <param name="status">The warehouse's status.</param>
    /// <param name="name">Its name in the request's language.</param>
    /// <param name="countNumber">The running count's number when it is being counted.</param>
    public static Refusal? Of(WarehouseStatus status, string name, string? countNumber) => status switch
    {
        WarehouseStatus.Inactive => new Refusal("Warehouse.Inactive", [name]),
        WarehouseStatus.Counting => new Refusal("Warehouse.Counting", [name, countNumber ?? string.Empty]),
        _ => null
    };

    /// <summary>The number of the warehouse's running count, or null.</summary>
    public static Task<string?> RunningNumberAsync(this IQueryable<StockCount> counts, int warehouseId, CancellationToken cancellationToken)
        => counts
            .Where(c => c.WarehouseId == warehouseId && c.Status == StockCountStatus.InProgress)
            .Select(c => c.Number)
            .FirstOrDefaultAsync(cancellationToken);
}
