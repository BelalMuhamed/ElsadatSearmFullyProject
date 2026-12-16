namespace Domain.Enums;

/// <summary>A warehouse's state (contract M4 §1.4). Never set by hand: counts and (de)activation change it.</summary>
public enum WarehouseStatus : byte
{
    /// <summary>شغال.</summary>
    Active = 1,

    /// <summary>جرد شغال: no movement until the count is approved or cancelled (D127).</summary>
    Counting = 2,

    /// <summary>موقوف.</summary>
    Inactive = 3
}
