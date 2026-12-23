using Domain.Common;
using Domain.Entities.Commonitems;
using Domain.Entities.Finance;
using Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace Domain.Entities.Purchases;

/// <summary>
/// Goods going back to a supplier from one confirmed invoice (contract M6 §1.7): draft → confirmed → cancelled.
/// A draft holds no quantity; everything is checked again when it is confirmed (D173). «A cancellation is
/// waiting» is read from the approval requests, as for the invoice.
/// </summary>
[Audited(AuditAreas.Purchases, ReferenceProperty = nameof(Number), Only = [nameof(Reason)])]
public class PurchaseReturn : BaseEntity, IAuditedEntity
{
    public const int NumberMaxLength = 30;
    public const int ReasonMaxLength = 500;
    public const int CancelReasonMaxLength = 500;

    /// <summary><c>RET-P-0001</c>, taken when it is confirmed; null while it is a draft.</summary>
    public string? Number { get; set; }

    /// <summary>Never changes after the first save.</summary>
    public int PurchaseInvoiceId { get; set; }
    public PurchaseInvoice PurchaseInvoice { get; set; } = null!;

    public PurchaseReturnStatus Status { get; set; } = PurchaseReturnStatus.Draft;

    /// <summary>Why the goods go back; needed even in a draft.</summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>At the purchase price after every discount, before VAT.</summary>
    public decimal NetAmount { get; set; }

    public decimal VatAmount { get; set; }

    /// <summary>What is taken off the supplier's balance.</summary>
    public decimal TotalAmount { get; set; }

    /// <summary>
    /// <see cref="NetAmount"/> − what the goods cost the stock (D165): above zero is a gain. Null until confirmed.
    /// </summary>
    public decimal? CostDifference { get; set; }

    /// <summary>The confirmation's entry; null when the goods were free and cost nothing.</summary>
    public int? JournalEntryId { get; set; }
    public JournalEntries? JournalEntry { get; set; }

    public DateTime? ConfirmedAt { get; set; }

    /// <summary><c>ApplicationUser.Id</c>.</summary>
    public string? ConfirmedBy { get; set; }

    public DateTime? CancelledAt { get; set; }

    /// <summary><c>ApplicationUser.Id</c>.</summary>
    public string? CancelledBy { get; set; }

    public string? CancelReason { get; set; }

    public List<PurchaseReturnLine> Lines { get; set; } = [];

    /// <inheritdoc />
    public string? CreatedBy { get; set; }

    /// <inheritdoc />
    public DateTime CreatedAt { get; set; }

    /// <inheritdoc />
    public string? UpdatedBy { get; set; }

    /// <inheritdoc />
    public DateTime? UpdatedAt { get; set; }

    /// <summary>Two saves of the same return: the second fails with 409 (D33).</summary>
    [Timestamp]
    public byte[] RowVersion { get; set; } = [];
}

/// <summary>How much of one invoice line leaves one warehouse; a line leaving two warehouses is two rows (D172).</summary>
public class PurchaseReturnLine
{
    public int PurchaseReturnId { get; set; }
    public PurchaseReturn PurchaseReturn { get; set; } = null!;

    public int PurchaseInvoiceLineId { get; set; }
    public PurchaseInvoiceLine InvoiceLine { get; set; } = null!;

    public int WarehouseId { get; set; }
    public Warehouse Warehouse { get; set; } = null!;

    public decimal Quantity { get; set; }

    /// <summary>Its value before VAT.</summary>
    public decimal NetAmount { get; set; }

    /// <summary>The average cost it left at; a cancellation brings it back at the same (D171). Null until confirmed.</summary>
    public decimal? UnitCost { get; set; }
}
