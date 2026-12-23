namespace Domain.Common;

/// <summary>
/// What a notification opens (<c>Notification.LinkKind</c>); the client maps each value to a screen.
/// Each module adds its own when it starts sending notifications. Never rename a value: old rows keep it.
/// </summary>
public static class NotificationLinks
{
    /// <summary>An approval request (F7); <c>LinkId</c> is its id.</summary>
    public const string ApprovalRequest = "ApprovalRequest";

    /// <summary>A product's file and stock card (M4); <c>LinkId</c> is the product id.</summary>
    public const string Product = "Product";

    /// <summary>A transfer between warehouses (M4); <c>LinkId</c> is its id.</summary>
    public const string StockTransfer = "StockTransfer";

    /// <summary>A stock count (M4, D136); <c>LinkId</c> is its id.</summary>
    public const string StockCount = "StockCount";

    /// <summary>What a warehouse received of a purchase (M6 §2.5); <c>LinkId</c> is <c>{invoiceId}-{warehouseId}</c>.</summary>
    public const string PurchaseReceipt = "PurchaseReceipt";

    /// <summary>A purchase return (M6 §2.7); <c>LinkId</c> is its id.</summary>
    public const string PurchaseReturn = "PurchaseReturn";

    /// <summary>What leaves a warehouse in a purchase return (M6 §2.5); <c>LinkId</c> is <c>{returnId}-{warehouseId}</c>.</summary>
    public const string PurchaseReturnSlip = "PurchaseReturnSlip";
}
