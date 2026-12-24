using Application.Common;
using Application.DTOs.Purchases;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Purchases;
using Domain.Common;
using Domain.Entities.Purchases;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Printing;
using Infrastructure.Services.Inventory;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Infrastructure.Services.Purchases;

/// <inheritdoc cref="IPurchaseInvoiceDetailsService" />
public sealed class PurchaseInvoiceDetailsService(
    AppDbContext context,
    IPurchaseCancellationService cancellation,
    ICurrentUserService currentUser,
    ILocalizationService localization) : IPurchaseInvoiceDetailsService
{
    private const string NotFound = "Purchase.NotFound";

    /// <inheritdoc />
    public async Task<Result<PurchaseInvoiceDetailsDto>> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var invoice = await context.PurchaseInvoices
            .AsNoTracking()
            .AsSplitQuery()
            .Include(i => i.Supplier)
            .Include(i => i.Lines).ThenInclude(l => l.Product)
            .Include(i => i.Lines).ThenInclude(l => l.Receipts).ThenInclude(r => r.Warehouse)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
        if (invoice is null)
            return Result<PurchaseInvoiceDetailsDto>.FailureKey(NotFound, HttpStatusCode.NotFound);

        var history = await PurchaseHistory.LoadAsync(
            context, id, PurchaseStamps.Of(invoice), ApprovalType.PurchaseInvoiceCancel, JournalSourceType.PurchaseInvoice, cancellationToken);

        var showPrices = PurchasePrices.CanSee(currentUser);
        return Result<PurchaseInvoiceDetailsDto>.Success(new PurchaseInvoiceDetailsDto(
            invoice.Id,
            invoice.Number,
            new PurchaseSupplierDto(invoice.SupplierId, invoice.Supplier.Name, invoice.Supplier.Phone, invoice.Supplier.IsActive),
            invoice.SupplierInvoiceNumber,
            invoice.SupplierInvoiceDate,
            invoice.SupplierInvoiceDate ?? DateOnly.FromDateTime(CompanyClock.ToLocal(invoice.CreatedAt)),
            invoice.Status.ToString(),
            showPrices ? invoice.DiscountType?.ToString() : null,
            showPrices ? invoice.DiscountValue : null,
            invoice.VatRate,
            showPrices ? invoice.LinesTotal : null,
            showPrices ? invoice.DiscountAmount : null,
            showPrices ? invoice.NetAmount : null,
            showPrices ? invoice.VatAmount : null,
            showPrices ? invoice.TotalAmount : null,
            invoice.Note,
            invoice.CancelReason,
            history.CancelPending,
            invoice.Lines.OrderBy(l => l.Id).Select(l => LineDto(l, showPrices)).ToList(),
            history.Entries,
            await ReturnsAsync(id, showPrices, cancellationToken),
            history.Timeline,
            await ActionsAsync(invoice, history.CancelPending is not null, cancellationToken),
            RowVersions.ToText(invoice.RowVersion)));
    }

    /// <inheritdoc />
    public async Task<Result<PurchaseReceiptSlipDto>> ReceiptAsync(int id, int warehouseId, CancellationToken cancellationToken = default)
    {
        // The same answer whether it doesn't exist or isn't theirs, so nothing is learned from it.
        if (!currentUser.HasPermission(PurchasesPermissions.InvoicesView)
            && !await context.WarehouseKeepers.KeepsAsync(warehouseId, currentUser.RequireUserId(), cancellationToken))
            return Result<PurchaseReceiptSlipDto>.FailureKey(NotFound, HttpStatusCode.NotFound);

        var language = localization.CurrentLanguage;
        var rows = await context.PurchaseInvoiceReceipts
            .AsNoTracking()
            .Where(r => r.Line.PurchaseInvoiceId == id && r.WarehouseId == warehouseId)
            .OrderBy(r => r.PurchaseInvoiceLineId)
            .Select(r => new { r.Line.ProductId, r.Line.Product.Code, r.Line.Product.NameAr, r.Line.Product.NameEn, r.Quantity })
            .ToListAsync(cancellationToken);
        if (rows.Count == 0)
            return Result<PurchaseReceiptSlipDto>.FailureKey(NotFound, HttpStatusCode.NotFound);

        var head = await context.PurchaseInvoices
            .AsNoTracking()
            .Where(i => i.Id == id)
            .Select(i => new
            {
                i.Number,
                Supplier = i.Supplier.Name,
                i.SupplierInvoiceNumber,
                i.ConfirmedAt,
                ConfirmedBy = context.Users.Where(u => u.Id == i.ConfirmedBy).Select(u => u.FullName).FirstOrDefault(),
                i.Status,
                Warehouse = context.Warehouses.Where(w => w.Id == warehouseId).Select(w => new { w.NameAr, w.NameEn }).First()
            })
            .FirstAsync(cancellationToken);

        // The keeper counts products, not invoice lines: a paid and a free line of one product are one row.
        var lines = rows
            .GroupBy(r => r.ProductId)
            .Select(g => new PurchaseReceiptSlipLineDto(g.Key, g.First().Code, LocalizedNames.Pick(g.First().NameAr, g.First().NameEn, language), g.Sum(r => r.Quantity)))
            .ToList();
        return Result<PurchaseReceiptSlipDto>.Success(new PurchaseReceiptSlipDto(
            id, head.Number!, warehouseId, LocalizedNames.Pick(head.Warehouse.NameAr, head.Warehouse.NameEn, language),
            head.Supplier, head.SupplierInvoiceNumber, PurchaseHistory.Utc(head.ConfirmedAt!.Value), head.ConfirmedBy,
            head.Status == PurchaseInvoiceStatus.Cancelled, lines.Sum(l => l.Quantity), lines));
    }

    private PurchaseInvoiceLineDto LineDto(PurchaseInvoiceLine line, bool showPrices) => new(
        line.Id,
        line.ProductId,
        line.Product.Code,
        LocalizedNames.Pick(line.Product.NameAr, line.Product.NameEn, localization.CurrentLanguage),
        line.Product.IsActive,
        line.Quantity,
        showPrices ? line.UnitPrice : null,
        showPrices ? line.DiscountType?.ToString() : null,
        showPrices ? line.DiscountValue : null,
        showPrices ? line.DiscountAmount : null,
        showPrices ? line.LineTotal : null,
        showPrices ? line.NetAmount : null,
        showPrices ? PurchaseTotals.UnitCost(line.NetAmount, line.Quantity) : null,
        line.Receipts
            .OrderBy(r => r.WarehouseId)
            .Select(r => new PurchaseLineReceiptDto(
                r.WarehouseId, LocalizedNames.Pick(r.Warehouse.NameAr, r.Warehouse.NameEn, localization.CurrentLanguage), r.Quantity))
            .ToList());

    /// <summary>Its returns, newest first; empty for a reader who may not see returns.</summary>
    private async Task<IReadOnlyList<PurchaseInvoiceReturnDto>> ReturnsAsync(int id, bool showPrices, CancellationToken cancellationToken)
    {
        if (!currentUser.HasPermission(PurchasesPermissions.ReturnsView))
            return [];
        var rows = await context.PurchaseReturns
            .AsNoTracking()
            .Where(r => r.PurchaseInvoiceId == id)
            .OrderByDescending(r => r.Id)
            .Select(r => new { r.Id, r.Number, At = r.ConfirmedAt ?? r.CreatedAt, r.Status, r.TotalAmount })
            .ToListAsync(cancellationToken);
        return rows.ConvertAll(r => new PurchaseInvoiceReturnDto(
            r.Id, r.Number, DateOnly.FromDateTime(CompanyClock.ToLocal(r.At)), r.Status.ToString(), showPrices ? r.TotalAmount : null));
    }

    /// <summary>Why nothing of it can go back, whatever the stock holds; null when something can.</summary>
    private async Task<string?> ReturnRefusalAsync(int id, CancellationToken cancellationToken)
    {
        var source = await PurchaseReturnChecks.LoadAsync(context, id, cancellationToken);
        if (PurchaseReturnChecks.InvoiceRefusal(source) is { } refusal)
            return localization.Resolve(refusal.Key, refusal.Args);
        return source!.Lines.All(l => l.Left == 0) ? localization.Resolve("PurchaseReturn.NothingLeft") : null;
    }

    private async Task<PurchaseInvoiceActionsDto> ActionsAsync(PurchaseInvoice invoice, bool cancelPending, CancellationToken cancellationToken)
    {
        var draftOnly = invoice.Status == PurchaseInvoiceStatus.Draft ? null : localization.Resolve("Purchase.NotDraft");
        var confirm = PurchaseConfirmationService.InvoiceRefusal(invoice, localization.CurrentLanguage) is { } refused
            ? localization.Resolve(refused.Key, refused.Args)
            : null;
        string? cancel;
        if (cancelPending)
            cancel = localization.Resolve(PurchaseCancellationService.CancelPending);
        else
            cancel = (await cancellation.RefusalsAsync([invoice.Id], cancellationToken))[invoice.Id] is { } refusal
                ? localization.Resolve(refusal.MessageKey, refusal.Args)
                : null;

        string? Reason(string permission, string? reason)
            => currentUser.HasPermission(permission) ? reason : localization.Resolve(ErrorCodes.PermissionDenied);
        var edit = Reason(PurchasesPermissions.InvoicesUpdate, draftOnly);
        var delete = Reason(PurchasesPermissions.InvoicesDelete, draftOnly);
        confirm = Reason(PurchasesPermissions.InvoicesConfirm, confirm);
        var cancelNow = Reason(PurchasesPermissions.InvoicesApprove, cancel);
        var request = Reason(PurchasesPermissions.InvoicesUpdate, cancel);
        var goBack = Reason(PurchasesPermissions.ReturnsCreate, await ReturnRefusalAsync(invoice.Id, cancellationToken));
        return new PurchaseInvoiceActionsDto(
            edit is null, edit, delete is null, delete, confirm is null, confirm, cancelNow is null, cancelNow, request is null, request,
            goBack is null, goBack);
    }
}
