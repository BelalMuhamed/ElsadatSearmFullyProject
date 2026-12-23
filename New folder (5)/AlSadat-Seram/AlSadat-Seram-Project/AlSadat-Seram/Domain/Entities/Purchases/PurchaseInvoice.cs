using Domain.Common;
using Domain.Entities.Commonitems;
using Domain.Entities.Finance;
using Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace Domain.Entities.Purchases;

/// <summary>
/// A supplier's invoice (contract M6 §1.2): draft → confirmed → cancelled. Every amount is computed by the
/// server. «A cancellation is waiting» isn't a status: it is read from the approval requests. The change log gets
/// the status from its own events (confirmed, cancelled), so <c>Status</c> isn't diffed too.
/// </summary>
[Audited(AuditAreas.Purchases, ReferenceProperty = nameof(Number), Only =
    [nameof(SupplierInvoiceNumber), nameof(SupplierInvoiceDate), nameof(DiscountType), nameof(DiscountValue),
     nameof(VatRate), nameof(Note)])]
public class PurchaseInvoice : BaseEntity, IAuditedEntity
{
    public const int NumberMaxLength = 30;
    public const int SupplierInvoiceNumberMaxLength = 50;
    public const int NoteMaxLength = 500;
    public const int CancelReasonMaxLength = 500;

    /// <summary>The most lines one invoice holds.</summary>
    public const int MaxLines = 500;

    /// <summary><c>PUR-0216</c>, taken when it is confirmed (D164); null while it is a draft.</summary>
    public string? Number { get; set; }

    public int SupplierId { get; set; }
    public Supplier Supplier { get; set; } = null!;

    /// <summary>The number on the supplier's paper; optional, and a repeated one only warns (D168).</summary>
    public string? SupplierInvoiceNumber { get; set; }

    /// <summary>The date on the supplier's paper; the entry is dated the confirmation day (D170).</summary>
    public DateOnly? SupplierInvoiceDate { get; set; }

    public PurchaseInvoiceStatus Status { get; set; } = PurchaseInvoiceStatus.Draft;

    /// <summary>The invoice discount as typed; null with <see cref="DiscountValue"/> = none.</summary>
    public DiscountType? DiscountType { get; set; }

    public decimal? DiscountValue { get; set; }

    /// <summary>Starts from the company's rate, editable per invoice (D10), 0–100.</summary>
    public decimal VatRate { get; set; }

    /// <summary>The lines after their own discounts.</summary>
    public decimal LinesTotal { get; set; }

    /// <summary>The invoice discount in money.</summary>
    public decimal DiscountAmount { get; set; }

    /// <summary>Before VAT.</summary>
    public decimal NetAmount { get; set; }

    public decimal VatAmount { get; set; }

    /// <summary>What we owe the supplier for it.</summary>
    public decimal TotalAmount { get; set; }

    public string? Note { get; set; }

    /// <summary>The confirmation's entry.</summary>
    public int? JournalEntryId { get; set; }
    public JournalEntries? JournalEntry { get; set; }

    public DateTime? ConfirmedAt { get; set; }

    /// <summary><c>ApplicationUser.Id</c>.</summary>
    public string? ConfirmedBy { get; set; }

    public DateTime? CancelledAt { get; set; }

    /// <summary><c>ApplicationUser.Id</c>.</summary>
    public string? CancelledBy { get; set; }

    public string? CancelReason { get; set; }

    public List<PurchaseInvoiceLine> Lines { get; set; } = [];

    /// <inheritdoc />
    public string? CreatedBy { get; set; }

    /// <inheritdoc />
    public DateTime CreatedAt { get; set; }

    /// <inheritdoc />
    public string? UpdatedBy { get; set; }

    /// <inheritdoc />
    public DateTime? UpdatedAt { get; set; }

    /// <summary>Two saves of the same invoice: the second fails with 409 (D33).</summary>
    [Timestamp]
    public byte[] RowVersion { get; set; } = [];
}

/// <summary>One line of a purchase invoice; a product may be on several (D170), e.g. a paid quantity and a free one.</summary>
public class PurchaseInvoiceLine : BaseEntity
{
    public int PurchaseInvoiceId { get; set; }
    public PurchaseInvoice PurchaseInvoice { get; set; } = null!;

    public int ProductId { get; set; }
    public Products Product { get; set; } = null!;

    public decimal Quantity { get; set; }

    /// <summary>Before any discount; zero = free goods.</summary>
    public decimal UnitPrice { get; set; }

    /// <summary>The line discount as typed.</summary>
    public DiscountType? DiscountType { get; set; }

    public decimal? DiscountValue { get; set; }

    /// <summary>The line discount in money.</summary>
    public decimal DiscountAmount { get; set; }

    /// <summary>After the line discount.</summary>
    public decimal LineTotal { get; set; }

    /// <summary>After its share of the invoice discount, before VAT: what the stock cost and a return are built on.</summary>
    public decimal NetAmount { get; set; }

    /// <summary>Where it was received; empty until the invoice is confirmed.</summary>
    public List<PurchaseInvoiceReceipt> Receipts { get; set; } = [];
}

/// <summary>How much of a line one warehouse received (D169). Written at confirmation and never changed.</summary>
public class PurchaseInvoiceReceipt
{
    public int PurchaseInvoiceLineId { get; set; }
    public PurchaseInvoiceLine Line { get; set; } = null!;

    public int WarehouseId { get; set; }
    public Warehouse Warehouse { get; set; } = null!;

    public decimal Quantity { get; set; }
}
