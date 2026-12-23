namespace Domain.Enums;

/// <summary>Where a purchase invoice stands (contract M6 §1.1). Stored as <c>tinyint</c>: never renumber a member.</summary>
public enum PurchaseInvoiceStatus : byte
{
    /// <summary>مسودة: no number; it can be edited and really deleted (D164).</summary>
    Draft = 1,

    /// <summary>مؤكدة: the goods are in and the entry is posted; never edited.</summary>
    Confirmed = 2,

    /// <summary>ملغاة: reversed after it was confirmed.</summary>
    Cancelled = 3
}
