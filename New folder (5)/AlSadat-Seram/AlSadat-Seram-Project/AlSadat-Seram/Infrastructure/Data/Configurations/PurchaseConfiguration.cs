using Domain.Entities.Purchases;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Configurations;

/// <summary>Purchase invoices (contract M6 §1.2).</summary>
public sealed class PurchaseInvoiceConfiguration : IEntityTypeConfiguration<PurchaseInvoice>
{
    public void Configure(EntityTypeBuilder<PurchaseInvoice> b)
    {
        b.ToTable("PurchaseInvoices");
        b.Property(i => i.Number).HasMaxLength(PurchaseInvoice.NumberMaxLength);
        b.Property(i => i.SupplierInvoiceNumber).HasMaxLength(PurchaseInvoice.SupplierInvoiceNumberMaxLength);
        b.Property(i => i.DiscountValue).HasColumnType("decimal(18,2)");
        b.Property(i => i.VatRate).HasColumnType("decimal(5,2)");
        b.Property(i => i.LinesTotal).HasColumnType("decimal(18,2)");
        b.Property(i => i.DiscountAmount).HasColumnType("decimal(18,2)");
        b.Property(i => i.NetAmount).HasColumnType("decimal(18,2)");
        b.Property(i => i.VatAmount).HasColumnType("decimal(18,2)");
        b.Property(i => i.TotalAmount).HasColumnType("decimal(18,2)");
        b.Property(i => i.Note).HasMaxLength(PurchaseInvoice.NoteMaxLength);
        b.Property(i => i.CancelReason).HasMaxLength(PurchaseInvoice.CancelReasonMaxLength);
        b.Property(i => i.ConfirmedBy).HasMaxLength(450);
        b.Property(i => i.CancelledBy).HasMaxLength(450);
        b.Property(i => i.CreatedBy).HasMaxLength(450);
        b.Property(i => i.UpdatedBy).HasMaxLength(450);

        b.HasOne(i => i.Supplier).WithMany().HasForeignKey(i => i.SupplierId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(i => i.JournalEntry).WithMany().HasForeignKey(i => i.JournalEntryId).OnDelete(DeleteBehavior.NoAction);

        b.HasIndex(i => i.Number).IsUnique().HasFilter("[Number] IS NOT NULL");
        b.HasIndex(i => new { i.Status, i.CreatedAt });
        // Not unique: a repeated supplier number only warns (D168).
        b.HasIndex(i => new { i.SupplierId, i.SupplierInvoiceNumber });
        b.HasIndex(i => new { i.SupplierId, i.ConfirmedAt });
    }
}

/// <summary>The lines of a purchase invoice (contract M6 §1.3).</summary>
public sealed class PurchaseInvoiceLineConfiguration : IEntityTypeConfiguration<PurchaseInvoiceLine>
{
    public void Configure(EntityTypeBuilder<PurchaseInvoiceLine> b)
    {
        b.ToTable("PurchaseInvoiceLines");
        b.Property(l => l.Quantity).HasColumnType("decimal(18,3)");
        b.Property(l => l.UnitPrice).HasColumnType("decimal(18,2)");
        b.Property(l => l.DiscountValue).HasColumnType("decimal(18,2)");
        b.Property(l => l.DiscountAmount).HasColumnType("decimal(18,2)");
        b.Property(l => l.LineTotal).HasColumnType("decimal(18,2)");
        b.Property(l => l.NetAmount).HasColumnType("decimal(18,2)");

        // Removing a draft's line removes it in the same save; the database itself never cascades (D21).
        b.HasOne(l => l.PurchaseInvoice).WithMany(i => i.Lines).HasForeignKey(l => l.PurchaseInvoiceId).OnDelete(DeleteBehavior.ClientCascade);
        b.HasOne(l => l.Product).WithMany().HasForeignKey(l => l.ProductId).OnDelete(DeleteBehavior.NoAction);
    }
}

/// <summary>What each warehouse received of a line (contract M6 §1.3, D169).</summary>
public sealed class PurchaseInvoiceReceiptConfiguration : IEntityTypeConfiguration<PurchaseInvoiceReceipt>
{
    public void Configure(EntityTypeBuilder<PurchaseInvoiceReceipt> b)
    {
        b.ToTable("PurchaseInvoiceReceipts");
        b.HasKey(r => new { r.PurchaseInvoiceLineId, r.WarehouseId });
        b.Property(r => r.Quantity).HasColumnType("decimal(18,3)");
        b.HasOne(r => r.Line).WithMany(l => l.Receipts).HasForeignKey(r => r.PurchaseInvoiceLineId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(r => r.Warehouse).WithMany().HasForeignKey(r => r.WarehouseId).OnDelete(DeleteBehavior.NoAction);
    }
}
