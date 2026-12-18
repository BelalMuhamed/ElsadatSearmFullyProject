using Domain.Enums;

namespace Infrastructure.Services.Inventory;

/// <summary>Why a warehouse accepts no movement (contract M4 §1.7, D127): the message key and its arguments.</summary>
internal sealed record WarehouseRefusal(string Key, object[] Args);

/// <summary>The one place that decides whether a warehouse can move stock.</summary>
internal static class WarehouseRefusals
{
    /// <summary>Null when the warehouse is active.</summary>
    /// <param name="status">The warehouse's status.</param>
    /// <param name="name">Its name in the request's language.</param>
    /// <param name="countNumber">The running count's number when it is being counted.</param>
    public static WarehouseRefusal? Of(WarehouseStatus status, string name, string? countNumber) => status switch
    {
        WarehouseStatus.Inactive => new WarehouseRefusal("Warehouse.Inactive", [name]),
        WarehouseStatus.Counting => new WarehouseRefusal("Warehouse.Counting", [name, countNumber ?? string.Empty]),
        _ => null
    };
}
