namespace Domain.Enums;

/// <summary>Where a purchase return stands (contract M6 §1.7). Stored as <c>tinyint</c>: never renumber.</summary>
public enum PurchaseReturnStatus : byte
{
    /// <summary>Prepared, waiting for whoever confirms (D173): no number, no stock, no entry.</summary>
    Draft = 1,

    /// <summary>The goods left and the supplier's balance dropped.</summary>
    Confirmed = 2,

    /// <summary>The goods came back and the entry was reversed (D171).</summary>
    Cancelled = 3
}
