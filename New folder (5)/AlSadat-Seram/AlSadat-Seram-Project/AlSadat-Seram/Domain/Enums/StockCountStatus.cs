namespace Domain.Enums;

/// <summary>A stock count's state (contract M4 §1.9). Stored as <c>tinyint</c>: never renumber.</summary>
public enum StockCountStatus : byte
{
    /// <summary>جاري: the warehouse accepts no movement (D127).</summary>
    InProgress = 1,

    /// <summary>معتمد: the stock was set to what was counted.</summary>
    Approved = 2,

    /// <summary>ملغي: nothing moved.</summary>
    Cancelled = 3
}
