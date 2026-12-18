namespace Domain.Enums;

/// <summary>Why stock moved between two warehouses (contract M4 §1.8). Stored as <c>tinyint</c>: never renumber.</summary>
public enum TransferReason : byte
{
    /// <summary>تحويل عادي.</summary>
    Normal = 1,

    /// <summary>قفل مخزن: deactivating a warehouse moved everything it held.</summary>
    WarehouseClosing = 2
}
