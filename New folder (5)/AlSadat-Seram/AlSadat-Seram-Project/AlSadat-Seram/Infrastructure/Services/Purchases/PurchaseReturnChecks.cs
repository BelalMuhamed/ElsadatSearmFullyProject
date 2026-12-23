using Application.Common;
using Domain.Common;
using Domain.Entities.Purchases;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Services.Inventory;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Infrastructure.Services.Purchases;

/// <summary>An invoice with what its confirmed returns took.</summary>
internal sealed record ReturnableInvoice(PurchaseInvoice Invoice, IReadOnlyList<ReturnableLine> Lines, ReturnableAmounts Amounts, bool CancelPending);

/// <summary>A return that passed every check, with its amounts and the averages its goods cost now.</summary>
internal sealed record CheckedReturn(
    PurchaseInvoice Invoice,
    PurchaseReturning Totals,
    IReadOnlyDictionary<(int WarehouseId, int ProductId), decimal> UnitCosts,
    IReadOnlyDictionary<int, WarehouseState> Warehouses);

/// <summary>
/// What a purchase return is checked against (contract M6 §1.7, §2.7). The preview, the draft, the confirmation
/// and «can I confirm?» on its page all come here, so they refuse for the same reasons.
/// </summary>
internal static class PurchaseReturnChecks
{
    /// <summary>The invoice, its lines with what went back of each, and whether its cancellation is waiting; null when it doesn't exist.</summary>
    public static async Task<ReturnableInvoice?> LoadAsync(AppDbContext context, int invoiceId, CancellationToken cancellationToken)
    {
        var invoice = await context.PurchaseInvoices
            .AsNoTracking()
            .Include(i => i.Supplier)
            .Include(i => i.Lines).ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(i => i.Id == invoiceId, cancellationToken);
        if (invoice is null)
            return null;

        var returned = await context.PurchaseReturnLines
            .Where(l => l.PurchaseReturn.PurchaseInvoiceId == invoiceId && l.PurchaseReturn.Status == PurchaseReturnStatus.Confirmed)
            .GroupBy(l => l.PurchaseInvoiceLineId)
            .Select(g => new { LineId = g.Key, Quantity = g.Sum(l => l.Quantity), Net = g.Sum(l => l.NetAmount) })
            .ToDictionaryAsync(g => g.LineId, cancellationToken);
        var returnedVat = await context.PurchaseReturns
            .Where(r => r.PurchaseInvoiceId == invoiceId && r.Status == PurchaseReturnStatus.Confirmed)
            .SumAsync(r => r.VatAmount, cancellationToken);
        var cancelPending = await context.ApprovalRequests.AnyAsync(
            a => a.Type == ApprovalType.PurchaseInvoiceCancel && a.SubjectId == invoiceId && a.Status == ApprovalStatus.Pending, cancellationToken);

        return new ReturnableInvoice(
            invoice,
            invoice.Lines
                .OrderBy(l => l.Id)
                .Select(l => returned.TryGetValue(l.Id, out var back)
                    ? new ReturnableLine(l.Id, l.ProductId, l.Quantity, l.NetAmount, back.Quantity, back.Net)
                    : new ReturnableLine(l.Id, l.ProductId, l.Quantity, l.NetAmount, 0m, 0m))
                .ToList(),
            new ReturnableAmounts(invoice.NetAmount, invoice.VatAmount, returned.Values.Sum(r => r.Net), returnedVat),
            cancelPending);
    }

    /// <summary>Why nothing of this invoice can go back, or null.</summary>
    public static PurchaseRefusal? InvoiceRefusal(ReturnableInvoice? source)
    {
        if (source is null)
            return new PurchaseRefusal("Purchase.NotFound", HttpStatusCode.NotFound);
        if (source.Invoice.Status != PurchaseInvoiceStatus.Confirmed)
            return new PurchaseRefusal("Purchase.NotConfirmed", HttpStatusCode.Conflict);
        return source.CancelPending ? new PurchaseRefusal(PurchaseCancellationService.CancelPending, HttpStatusCode.Conflict) : null;
    }

    /// <summary>Checks the return as if it were confirmed now. Under <see cref="PurchaseLocks.InvoiceAsync"/> the answer holds until the transaction ends.</summary>
    public static async Task<(PurchaseRefusal? Refusal, CheckedReturn? Return)> CheckAsync(
        AppDbContext context, string language, int invoiceId, IReadOnlyList<ReturnShare> shares, CancellationToken cancellationToken)
    {
        var source = await LoadAsync(context, invoiceId, cancellationToken);
        if ((InvoiceRefusal(source) ?? SharesRefusal(source!, shares, language)) is { } refusal)
            return (refusal, null);

        var totals = PurchaseReturning.Calculate(source!.Lines, source.Amounts, shares);
        var warehouseIds = totals.Shares.Select(s => s.WarehouseId).Distinct().ToList();
        var warehouses = await WarehousesAsync(context, warehouseIds, cancellationToken);
        if (warehouses.Count != warehouseIds.Count)
            return (new PurchaseRefusal("Warehouse.NotFound", HttpStatusCode.NotFound), null);
        if (warehouseIds.Select(id => warehouses[id].Refusal(language)).FirstOrDefault(r => r is not null) is { } blocked)
            return (new PurchaseRefusal(blocked.Key, HttpStatusCode.Conflict, blocked.Args), null);

        var productIds = totals.Shares.Select(s => s.ProductId).Distinct().ToList();
        var stocks = await context.Stocks
            .AsNoTracking()
            .Where(s => warehouseIds.Contains(s.WarehouseId) && productIds.Contains(s.ProductId))
            .ToDictionaryAsync(s => (s.WarehouseId, s.ProductId), s => (s.Quantity, s.AvgCost), cancellationToken);
        // A product on several lines leaves the same shelf, so its lines are counted together.
        foreach (var group in totals.Shares.GroupBy(s => (s.WarehouseId, s.ProductId)))
        {
            var available = stocks.GetValueOrDefault(group.Key).Quantity;
            if (available < group.Sum(s => s.Quantity))
                return (new PurchaseRefusal("Stock.InsufficientQuantity", HttpStatusCode.Conflict,
                    ProductName(source, group.First().LineId, language), warehouses[group.Key.WarehouseId].Name(language), Quantities.Format(available)), null);
        }

        return (null, new CheckedReturn(source.Invoice, totals, stocks.ToDictionary(s => s.Key, s => s.Value.AvgCost), warehouses));
    }

    /// <summary>What decides whether each warehouse can move stock; an unknown id is absent.</summary>
    public static Task<Dictionary<int, WarehouseState>> WarehousesAsync(
        AppDbContext context, IReadOnlyCollection<int> ids, CancellationToken cancellationToken)
        => context.Warehouses
            .AsNoTracking()
            .Where(w => ids.Contains(w.Id))
            .Select(w => new
            {
                w.Id,
                State = new WarehouseState(w.NameAr, w.NameEn, w.Status,
                    context.StockCounts.Where(c => c.WarehouseId == w.Id && c.Status == StockCountStatus.InProgress).Select(c => c.Number).FirstOrDefault())
            })
            .ToDictionaryAsync(w => w.Id, w => w.State, cancellationToken);

    private static PurchaseRefusal? SharesRefusal(ReturnableInvoice source, IReadOnlyList<ReturnShare> shares, string language)
    {
        if (shares.Count == 0)
            return new PurchaseRefusal("PurchaseReturn.NoLines", HttpStatusCode.BadRequest);

        return PurchaseReturning.ProblemOf(source.Lines, shares) switch
        {
            null => null,
            (ReturnProblem.InvalidQuantity, _) => new PurchaseRefusal(PurchaseDraftRules.InvalidQuantity, HttpStatusCode.BadRequest),
            // A confirmed invoice's lines never change, so this isn't its line at all.
            (ReturnProblem.UnknownLine, _) => new PurchaseRefusal(ErrorCodes.InvalidBody, HttpStatusCode.BadRequest),
            (ReturnProblem.TooMuch, var lineId) => new PurchaseRefusal("PurchaseReturn.TooMuch", HttpStatusCode.Conflict,
                ProductName(source, lineId, language), Quantities.Format(source.Lines.First(l => l.LineId == lineId).Left)),
            var other => throw new InvalidOperationException($"Unknown return problem {other}.")
        };
    }

    private static string ProductName(ReturnableInvoice source, int lineId, string language)
    {
        var product = source.Invoice.Lines.First(l => l.Id == lineId).Product;
        return LocalizedNames.Pick(product.NameAr, product.NameEn, language);
    }
}
