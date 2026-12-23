using Application.DTOs.Purchases;
using Domain.Entities.Purchases;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Printing;
using Infrastructure.Services.Parties;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Purchases;

/// <summary>A return with the date its list shows and sorts by.</summary>
public sealed class DatedPurchaseReturn
{
    public required PurchaseReturn Return { get; init; }

    /// <summary>The company-local day it was confirmed, or prepared while it is a draft.</summary>
    public required DateOnly Date { get; init; }
}

/// <summary>A purchase return as the list and the export read it.</summary>
public sealed class PurchaseReturnRow
{
    public required int Id { get; init; }
    public string? Number { get; init; }
    public required DateOnly Date { get; init; }
    public required int InvoiceId { get; init; }
    public required string InvoiceNumber { get; init; }
    public required string SupplierName { get; init; }
    public required decimal TotalAmount { get; init; }
    public required string Reason { get; init; }
    public required PurchaseReturnStatus Status { get; init; }
    public required bool CancelPending { get; init; }
    public string? CreatedBy { get; init; }
}

/// <summary>The queries of the purchase returns list, all translated to SQL.</summary>
public static class PurchaseReturnQueries
{
    private const string Utc = "UTC";

    /// <summary>The list's filters, shared with the export.</summary>
    public static IQueryable<DatedPurchaseReturn> Filtered(AppDbContext context, PurchaseReturnFilters filters)
    {
        var returns = context.PurchaseReturns.AsNoTracking();
        if (filters.SupplierId is { } supplierId)
            returns = returns.Where(r => r.PurchaseInvoice.SupplierId == supplierId);
        if (filters.WarehouseId is { } warehouseId)
            returns = returns.Where(r => r.Lines.Any(l => l.WarehouseId == warehouseId));
        if (PartyQueries.Clean(filters.Search) is { } term)
            returns = returns.Where(r => (r.Number != null && r.Number.Contains(term))
                                         || (r.PurchaseInvoice.Number != null && r.PurchaseInvoice.Number.Contains(term)));

        var zone = CompanyClock.TimeZone.Id;
        var dated = returns.Select(r => new DatedPurchaseReturn
        {
            Return = r,
            Date = DateOnly.FromDateTime(EF.Functions.AtTimeZone(EF.Functions.AtTimeZone(r.ConfirmedAt ?? r.CreatedAt, Utc), zone).Date)
        });
        if (filters.From is { } from)
            dated = dated.Where(d => d.Date >= from);
        if (filters.To is { } to)
            dated = dated.Where(d => d.Date <= to);
        return filters.Status is { } status ? WithStatus(context, dated, status) : dated;
    }

    /// <summary>The rows, newest first.</summary>
    public static IQueryable<PurchaseReturnRow> Rows(AppDbContext context, IQueryable<DatedPurchaseReturn> returns)
    {
        var pending = PendingCancellations(context);
        return returns
            .OrderByDescending(d => d.Date)
            .ThenByDescending(d => d.Return.Id)
            .Select(d => new PurchaseReturnRow
            {
                Id = d.Return.Id,
                Number = d.Return.Number,
                Date = d.Date,
                InvoiceId = d.Return.PurchaseInvoiceId,
                InvoiceNumber = d.Return.PurchaseInvoice.Number!,
                SupplierName = d.Return.PurchaseInvoice.Supplier.Name,
                TotalAmount = d.Return.TotalAmount,
                Reason = d.Return.Reason,
                Status = d.Return.Status,
                CancelPending = d.Return.Status == PurchaseReturnStatus.Confirmed && pending.Contains(d.Return.Id),
                CreatedBy = context.Users.Where(u => u.Id == d.Return.CreatedBy).Select(u => u.FullName).FirstOrDefault()
            });
    }

    private static IQueryable<DatedPurchaseReturn> WithStatus(
        AppDbContext context, IQueryable<DatedPurchaseReturn> returns, PurchaseReturnStatusFilter status)
    {
        var pending = PendingCancellations(context);
        return status switch
        {
            PurchaseReturnStatusFilter.Draft => returns.Where(d => d.Return.Status == PurchaseReturnStatus.Draft),
            PurchaseReturnStatusFilter.Confirmed => returns.Where(d =>
                d.Return.Status == PurchaseReturnStatus.Confirmed && !pending.Contains(d.Return.Id)),
            PurchaseReturnStatusFilter.CancelPending => returns.Where(d =>
                d.Return.Status == PurchaseReturnStatus.Confirmed && pending.Contains(d.Return.Id)),
            PurchaseReturnStatusFilter.Cancelled => returns.Where(d => d.Return.Status == PurchaseReturnStatus.Cancelled),
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown purchase return status filter.")
        };
    }

    /// <summary>The returns with a cancellation request waiting.</summary>
    private static IQueryable<int> PendingCancellations(AppDbContext context)
        => context.ApprovalRequests
            .Where(a => a.Type == ApprovalType.PurchaseReturnCancel && a.Status == ApprovalStatus.Pending && a.SubjectId != null)
            .Select(a => a.SubjectId!.Value);
}
