namespace Domain.Enums;

/// <summary>
/// The kind of a manual entry (screen 38, «نوع المرجع»). Stored as <c>tinyint</c>: never renumber a
/// member. Required on a manual entry, empty on a system one; a reversal takes the original's.
/// </summary>
public enum ManualJournalType : byte
{
    /// <summary>مصروفات تشغيل.</summary>
    OperatingExpenses = 1,

    /// <summary>تسوية.</summary>
    Adjustment = 2,

    /// <summary>قيد افتتاحي.</summary>
    Opening = 3
}
