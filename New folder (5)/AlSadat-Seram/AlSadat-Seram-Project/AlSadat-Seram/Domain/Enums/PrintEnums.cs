namespace Domain.Enums;

/// <summary>Paper sizes a document can be printed on (F12, screen 19). Stored as <c>tinyint</c>: never renumber.</summary>
public enum PaperSize : byte
{
    /// <summary>Full page: the whole company header.</summary>
    A4 = 1,

    /// <summary>Half page: short header (name and phone only, screen 75).</summary>
    A5 = 2
}

/// <summary>
/// The printed forms (F12). One document can have several (a sales invoice prints as «فاتورة عميل»
/// and «إذن صرف مخزن»). Stored as <c>tinyint</c>: never renumber a member, modules add theirs.
/// </summary>
public enum PrintTemplate : byte
{
    /// <summary>Customer invoice (فاتورة عميل) — screen 19.</summary>
    CustomerInvoice = 1,

    /// <summary>Warehouse issue note (إذن صرف مخزن) — screen 19.</summary>
    WarehouseIssueNote = 2,

    /// <summary>Account statement (كشف حساب), A4 — contract M3 §2.2.</summary>
    AccountStatement = 3,

    /// <summary>كارت الصنف: one product's movements in one warehouse (M4 §2.5).</summary>
    StockCard = 4,

    /// <summary>إذن تحويل: a transfer between warehouses with two signatures (M4 §1.8).</summary>
    StockTransfer = 5,

    /// <summary>ورقة العدّ: a count's products with empty boxes, without the book quantity (M4 §1.9).</summary>
    StockCountSheet = 6,

    /// <summary>فاتورة شراء, with prices (M6 §2.8).</summary>
    PurchaseInvoice = 7,

    /// <summary>إذن استلام: what one warehouse received of a purchase, without prices (M6 §2.8).</summary>
    PurchaseReceipt = 8,

    /// <summary>مرتجع شراء, with prices (M6 §2.8).</summary>
    PurchaseReturn = 9,

    /// <summary>إذن صرف: what leaves one warehouse in a purchase return, without prices (M6 §2.8).</summary>
    PurchaseReturnSlip = 10
}
