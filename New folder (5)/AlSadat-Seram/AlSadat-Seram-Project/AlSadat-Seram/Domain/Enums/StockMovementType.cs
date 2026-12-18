namespace Domain.Enums;

/// <summary>
/// Why stock moved (contract M4 §1.6). Stored as <c>tinyint</c> on <c>StockMovements.Type</c>:
/// never renumber a member, only add.
/// </summary>
public enum StockMovementType : byte
{
    /// <summary>رصيد افتتاحي: the opening-stock import (D125).</summary>
    OpeningBalance = 1,

    /// <summary>شراء.</summary>
    Purchase = 2,

    /// <summary>مرتجع شراء.</summary>
    PurchaseReturn = 3,

    /// <summary>بيع.</summary>
    Sale = 4,

    /// <summary>مرتجع بيع.</summary>
    SalesReturn = 5,

    /// <summary>تحويل وارد.</summary>
    TransferIn = 6,

    /// <summary>تحويل صادر.</summary>
    TransferOut = 7,

    /// <summary>فرق جرد: the only movement a warehouse under a running count accepts (D127).</summary>
    CountDifference = 8,

    /// <summary>إلغاء مستند: undoes a cancelled document's movements.</summary>
    Cancellation = 9
}
