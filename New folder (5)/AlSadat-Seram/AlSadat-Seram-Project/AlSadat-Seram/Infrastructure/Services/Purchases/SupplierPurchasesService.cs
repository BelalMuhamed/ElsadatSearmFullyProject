using Application.Common;
using Application.DTOs.Purchases;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Purchases;
using Domain.Common;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Printing;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Infrastructure.Services.Purchases;

/// <inheritdoc cref="ISupplierPurchasesService" />
public sealed class SupplierPurchasesService(
    AppDbContext context, ICurrentUserService currentUser, ILocalizationService localization, TimeProvider timeProvider) : ISupplierPurchasesService
{
    private const int MaxTopProducts = 5;
    private const int MaxSupplies = 3;

    /// <inheritdoc />
    public async Task<Result<SupplierPurchasesSummaryDto>> SummaryAsync(int supplierId, CancellationToken cancellationToken = default)
    {
        if (!await context.Suppliers.AnyAsync(s => s.Id == supplierId, cancellationToken))
            return Result<SupplierPurchasesSummaryDto>.FailureKey("Supplier.NotFound", HttpStatusCode.NotFound);

        var yearStart = CompanyClock.StartOfDayUtc(new DateOnly(CompanyClock.Now(timeProvider).Year, 1, 1));
        var confirmed = context.PurchaseInvoices.Where(i => i.SupplierId == supplierId && i.Status == PurchaseInvoiceStatus.Confirmed);
        var bought = await confirmed.Where(i => i.ConfirmedAt >= yearStart).SumAsync(i => i.TotalAmount, cancellationToken);
        var returned = await context.PurchaseReturns
            .Where(r => r.PurchaseInvoice.SupplierId == supplierId && r.Status == PurchaseReturnStatus.Confirmed && r.ConfirmedAt >= yearStart)
            .SumAsync(r => r.TotalAmount, cancellationToken);
        var first = await confirmed.MinAsync(i => i.ConfirmedAt, cancellationToken);
        var top = await TopProducts(context, supplierId).ToListAsync(cancellationToken);

        return Result<SupplierPurchasesSummaryDto>.Success(new SupplierPurchasesSummaryDto(
            PurchasePrices.CanSee(currentUser) ? bought - returned : null,
            first is { } at ? DateOnly.FromDateTime(CompanyClock.ToLocal(at)) : null,
            top.ConvertAll(p => new SupplierTopProductDto(LocalizedNames.Pick(p.NameAr, p.NameEn, localization.CurrentLanguage), p.Quantity))));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<int, SupplierPurchasesRowDto>> RowsAsync(
        IReadOnlyCollection<int> supplierIds, CancellationToken cancellationToken = default)
    {
        var dates = await PurchaseInvoiceQueries.Dated(context.PurchaseInvoices.AsNoTracking()
                .Where(i => supplierIds.Contains(i.SupplierId) && i.Status != PurchaseInvoiceStatus.Cancelled))
            .GroupBy(d => d.Invoice.SupplierId)
            .Select(g => new { SupplierId = g.Key, Last = g.Max(d => d.Date) })
            .ToListAsync(cancellationToken);
        var categories = await context.PurchaseInvoiceLines
            .Where(l => supplierIds.Contains(l.PurchaseInvoice.SupplierId) && l.PurchaseInvoice.Status != PurchaseInvoiceStatus.Cancelled)
            .GroupBy(l => new { l.PurchaseInvoice.SupplierId, l.Product.CategoryId, l.Product.Category.NameAr, l.Product.Category.NameEn })
            .Select(g => new { g.Key.SupplierId, g.Key.CategoryId, g.Key.NameAr, g.Key.NameEn, Lines = g.Count() })
            .ToListAsync(cancellationToken);

        var supplies = categories.ToLookup(c => c.SupplierId);
        return dates.ToDictionary(
            d => d.SupplierId,
            d => new SupplierPurchasesRowDto(
                supplies[d.SupplierId]
                    .OrderByDescending(c => c.Lines).ThenBy(c => c.CategoryId)
                    .Take(MaxSupplies)
                    .Select(c => LocalizedNames.Pick(c.NameAr, c.NameEn, localization.CurrentLanguage))
                    .ToList(),
                d.Last));
    }

    /// <summary>The products bought most from a supplier, less what went back of them; one that went back whole is left out.</summary>
    public static IQueryable<SupplierProductRow> TopProducts(AppDbContext context, int supplierId)
        => context.PurchaseInvoiceLines
            .Where(l => l.PurchaseInvoice.SupplierId == supplierId && l.PurchaseInvoice.Status == PurchaseInvoiceStatus.Confirmed)
            .Select(l => new
            {
                l.ProductId,
                l.Product.NameAr,
                l.Product.NameEn,
                Quantity = l.Quantity - (context.PurchaseReturnLines
                    .Where(r => r.PurchaseInvoiceLineId == l.Id && r.PurchaseReturn.Status == PurchaseReturnStatus.Confirmed)
                    .Sum(r => (decimal?)r.Quantity) ?? 0m)
            })
            .GroupBy(l => new { l.ProductId, l.NameAr, l.NameEn })
            .Select(g => new SupplierProductRow { ProductId = g.Key.ProductId, NameAr = g.Key.NameAr, NameEn = g.Key.NameEn, Quantity = g.Sum(l => l.Quantity) })
            .Where(p => p.Quantity > 0)
            .OrderByDescending(p => p.Quantity)
            .ThenBy(p => p.ProductId)
            .Take(MaxTopProducts);
}

/// <summary>A product and how much of it was bought.</summary>
public sealed class SupplierProductRow
{
    public required int ProductId { get; init; }
    public required string NameAr { get; init; }
    public string? NameEn { get; init; }
    public required decimal Quantity { get; init; }
}
