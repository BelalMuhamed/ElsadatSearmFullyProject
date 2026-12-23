using Application.DTOs.Purchases;
using Domain.Entities.Purchases;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Printing;
using Infrastructure.Services.Parties;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Purchases;

/// <summary>An invoice with the date its list shows and sorts by.</summary>
public sealed class DatedPurchaseInvoice
{
    public required PurchaseInvoice Invoice { get; init; }

    /// <summary>The date on the supplier's paper, or the company-local day it was entered.</summary>
    public required DateOnly Date { get; init; }
}

/// <summary>A purchase invoice as the list and the export read it.</summary>
public sealed class PurchaseInvoiceRow
{
    public required int Id { get; init; }
    public string? Number { get; init; }
    public required int SupplierId { get; init; }
    public required string SupplierName { get; init; }
    public string? SupplierInvoiceNumber { get; init; }
    public required DateOnly Date { get; init; }
    public required decimal TotalAmount { get; init; }
    public required PurchaseInvoiceStatus Status { get; init; }
    public required bool CancelPending { get; init; }
    public string? LastChangeBy { get; init; }
    public required DateTime LastChangeAt { get; init; }
}

/// <summary>A product with its last purchase; the price and time are null when it was never bought.</summary>
public sealed class LastPurchasePriceRow
{
    public required int ProductId { get; init; }
    public decimal? UnitPrice { get; init; }
    public DateTime? ConfirmedAt { get; init; }
}

/// <summary>The queries of the purchase invoices list, all translated to SQL.</summary>
public static class PurchaseInvoiceQueries
{
    private const string Utc = "UTC";

    /// <summary>Adds each invoice's date.</summary>
    public static IQueryable<DatedPurchaseInvoice> Dated(IQueryable<PurchaseInvoice> invoices)
    {
        var zone = CompanyClock.TimeZone.Id;
        return invoices.Select(i => new DatedPurchaseInvoice
        {
            Invoice = i,
            Date = i.SupplierInvoiceDate
                ?? DateOnly.FromDateTime(EF.Functions.AtTimeZone(EF.Functions.AtTimeZone(i.CreatedAt, Utc), zone).Date)
        });
    }

    /// <summary>The list's filters, shared with the export and the tiles.</summary>
    public static IQueryable<DatedPurchaseInvoice> Filtered(AppDbContext context, PurchaseInvoiceFilters filters)
    {
        var invoices = context.PurchaseInvoices.AsNoTracking();
        if (filters.SupplierId is { } supplierId)
            invoices = invoices.Where(i => i.SupplierId == supplierId);
        if (filters.WarehouseId is { } warehouseId)
            invoices = invoices.Where(i => i.Lines.Any(l => l.Receipts.Any(r => r.WarehouseId == warehouseId)));
        if (PartyQueries.Clean(filters.Search) is { } term)
            invoices = invoices.Where(i => (i.Number != null && i.Number.Contains(term))
                                           || (i.SupplierInvoiceNumber != null && i.SupplierInvoiceNumber.Contains(term)));

        var dated = Dated(invoices);
        if (filters.From is { } from)
            dated = dated.Where(d => d.Date >= from);
        if (filters.To is { } to)
            dated = dated.Where(d => d.Date <= to);
        return filters.Status is { } status ? WithStatus(context, dated, status) : dated;
    }

    /// <summary>The invoices of one status tile.</summary>
    public static IQueryable<DatedPurchaseInvoice> WithStatus(
        AppDbContext context, IQueryable<DatedPurchaseInvoice> invoices, PurchaseInvoiceStatusFilter status)
    {
        var pending = PendingCancellations(context);
        return status switch
        {
            PurchaseInvoiceStatusFilter.Draft => invoices.Where(d => d.Invoice.Status == PurchaseInvoiceStatus.Draft),
            PurchaseInvoiceStatusFilter.Confirmed => invoices.Where(d =>
                d.Invoice.Status == PurchaseInvoiceStatus.Confirmed && !pending.Contains(d.Invoice.Id)),
            PurchaseInvoiceStatusFilter.CancelPending => invoices.Where(d =>
                d.Invoice.Status == PurchaseInvoiceStatus.Confirmed && pending.Contains(d.Invoice.Id)),
            PurchaseInvoiceStatusFilter.Cancelled => invoices.Where(d => d.Invoice.Status == PurchaseInvoiceStatus.Cancelled),
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown purchase status filter.")
        };
    }

    /// <summary>The rows, newest first.</summary>
    public static IQueryable<PurchaseInvoiceRow> Rows(AppDbContext context, IQueryable<DatedPurchaseInvoice> invoices)
    {
        var pending = PendingCancellations(context);
        return invoices
            .OrderByDescending(d => d.Date)
            .ThenByDescending(d => d.Invoice.Id)
            .Select(d => new PurchaseInvoiceRow
            {
                Id = d.Invoice.Id,
                Number = d.Invoice.Number,
                SupplierId = d.Invoice.SupplierId,
                SupplierName = d.Invoice.Supplier.Name,
                SupplierInvoiceNumber = d.Invoice.SupplierInvoiceNumber,
                Date = d.Date,
                TotalAmount = d.Invoice.TotalAmount,
                Status = d.Invoice.Status,
                CancelPending = d.Invoice.Status == PurchaseInvoiceStatus.Confirmed && pending.Contains(d.Invoice.Id),
                LastChangeBy = context.Users
                    .Where(u => u.Id == (d.Invoice.UpdatedBy ?? d.Invoice.CreatedBy))
                    .Select(u => u.FullName)
                    .FirstOrDefault(),
                LastChangeAt = d.Invoice.UpdatedAt ?? d.Invoice.CreatedAt
            });
    }

    /// <summary>The newest confirmed, priced line of each product; free lines don't count.</summary>
    public static IQueryable<LastPurchasePriceRow> LastPrices(AppDbContext context, IReadOnlyCollection<int> productIds)
        => context.Products
            .Where(p => productIds.Contains(p.Id))
            .Select(p => new
            {
                p.Id,
                Last = context.PurchaseInvoiceLines
                    .Where(l => l.ProductId == p.Id && l.UnitPrice > 0 && l.PurchaseInvoice.Status == PurchaseInvoiceStatus.Confirmed)
                    .OrderByDescending(l => l.PurchaseInvoice.ConfirmedAt)
                    .ThenByDescending(l => l.Id)
                    .Select(l => new { UnitPrice = (decimal?)l.UnitPrice, l.PurchaseInvoice.ConfirmedAt })
                    .FirstOrDefault()
            })
            .Select(x => new LastPurchasePriceRow { ProductId = x.Id, UnitPrice = x.Last!.UnitPrice, ConfirmedAt = x.Last.ConfirmedAt });

    /// <summary>The invoices with a cancellation request waiting.</summary>
    private static IQueryable<int> PendingCancellations(AppDbContext context)
        => context.ApprovalRequests
            .Where(a => a.Type == ApprovalType.PurchaseInvoiceCancel && a.Status == ApprovalStatus.Pending && a.SubjectId != null)
            .Select(a => a.SubjectId!.Value);
}
