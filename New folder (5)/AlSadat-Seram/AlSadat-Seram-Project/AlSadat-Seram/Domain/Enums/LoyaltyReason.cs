namespace Domain.Enums;

/// <summary>
/// Why points moved (contract M5 §1.6). Stored as <c>tinyint</c>: never renumber a member. Reserved for
/// the modules that write them: <c>SalesReturn = 4</c> (M7), <c>TransferOut = 5</c>, <c>TransferIn = 6</c>,
/// <c>ToPlumber = 7</c>, <c>FromCustomer = 8</c>, <c>CouponsGenerated = 9</c> (M12).
/// </summary>
public enum LoyaltyReason : byte
{
    /// <summary>Opening balance, from the import (D154).</summary>
    OpeningBalance = 1,

    /// <summary>A confirmed sales invoice gives its customer the points of its products.</summary>
    InvoiceConfirmed = 2,

    /// <summary>A cancelled sales invoice takes them back.</summary>
    InvoiceCancelled = 3
}
