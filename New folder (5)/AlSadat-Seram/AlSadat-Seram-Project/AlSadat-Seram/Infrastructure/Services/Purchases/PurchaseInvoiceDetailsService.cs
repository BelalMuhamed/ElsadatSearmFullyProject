using Application.Common;
using Application.DTOs.FinanceDtos;
using Application.DTOs.Purchases;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Purchases;
using Domain.Common;
using Domain.Entities.Approvals;
using Domain.Entities.Purchases;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Printing;
using Infrastructure.Services.Inventory;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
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
    private const string JournalEntryKind = "JournalEntry";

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

        var requests = await context.ApprovalRequests
            .AsNoTracking()
            .Where(a => a.Type == ApprovalType.PurchaseInvoiceCancel && a.SubjectId == id)
            .OrderBy(a => a.Id)
            .ToListAsync(cancellationToken);
        var names = await UserNamesAsync(invoice, requests, cancellationToken);
        var pending = requests.Find(r => r.Status == ApprovalStatus.Pending);

        return Result<PurchaseInvoiceDetailsDto>.Success(new PurchaseInvoiceDetailsDto(
            invoice.Id,
            invoice.Number,
            new PurchaseSupplierDto(invoice.SupplierId, invoice.Supplier.Name, invoice.Supplier.Phone, invoice.Supplier.IsActive),
            invoice.SupplierInvoiceNumber,
            invoice.SupplierInvoiceDate,
            invoice.SupplierInvoiceDate ?? DateOnly.FromDateTime(CompanyClock.ToLocal(invoice.CreatedAt)),
            invoice.Status.ToString(),
            invoice.DiscountType?.ToString(),
            invoice.DiscountValue,
            invoice.VatRate,
            invoice.LinesTotal,
            invoice.DiscountAmount,
            invoice.NetAmount,
            invoice.VatAmount,
            invoice.TotalAmount,
            invoice.Note,
            invoice.CancelReason,
            pending is null ? null : new PurchaseCancelPendingDto(pending.Id, pending.Reason, Name(names, pending.CreatedBy), Utc(pending.CreatedAt)),
            invoice.Lines.OrderBy(l => l.Id).Select(LineDto).ToList(),
            await EntriesAsync(id, cancellationToken),
            Timeline(invoice, requests, names),
            await ActionsAsync(invoice, pending is not null, cancellationToken),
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
            head.Supplier, head.SupplierInvoiceNumber, Utc(head.ConfirmedAt!.Value), head.ConfirmedBy,
            head.Status == PurchaseInvoiceStatus.Cancelled, lines.Sum(l => l.Quantity), lines));
    }

    private PurchaseInvoiceLineDto LineDto(PurchaseInvoiceLine line) => new(
        line.Id,
        line.ProductId,
        line.Product.Code,
        LocalizedNames.Pick(line.Product.NameAr, line.Product.NameEn, localization.CurrentLanguage),
        line.Product.IsActive,
        line.Quantity,
        line.UnitPrice,
        line.DiscountType?.ToString(),
        line.DiscountValue,
        line.DiscountAmount,
        line.LineTotal,
        line.NetAmount,
        PurchaseTotals.UnitCost(line.NetAmount, line.Quantity),
        line.Receipts
            .OrderBy(r => r.WarehouseId)
            .Select(r => new PurchaseLineReceiptDto(
                r.WarehouseId, LocalizedNames.Pick(r.Warehouse.NameAr, r.Warehouse.NameEn, localization.CurrentLanguage), r.Quantity))
            .ToList());

    private async Task<IReadOnlyList<PurchaseEntryRefDto>> EntriesAsync(int id, CancellationToken cancellationToken)
    {
        var entries = await context.journalEntries
            .AsNoTracking()
            .Where(e => e.SourceType == JournalSourceType.PurchaseInvoice && e.SourceId == id && e.EntryNumber != null)
            .OrderBy(e => e.Id)
            .Select(e => new { e.Id, e.EntryNumber, e.EntryDate, e.Desc })
            .ToListAsync(cancellationToken);
        return entries.ConvertAll(e => new PurchaseEntryRefDto(e.EntryNumber!, DateOnly.FromDateTime(e.EntryDate), e.Desc ?? string.Empty,
            new JournalLinkDto(JournalEntryKind, e.Id.ToString(CultureInfo.InvariantCulture))));
    }

    private async Task<Dictionary<string, string>> UserNamesAsync(PurchaseInvoice invoice, List<ApprovalRequest> requests, CancellationToken cancellationToken)
    {
        var ids = new[] { invoice.CreatedBy, invoice.UpdatedBy, invoice.ConfirmedBy, invoice.CancelledBy }
            .Concat(requests.SelectMany(r => new[] { r.CreatedBy, r.DecidedBy }))
            .OfType<string>()
            .Distinct()
            .ToList();
        return await context.Users
            .Where(u => ids.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.FullName, cancellationToken);
    }

    private static List<PurchaseTimelineItemDto> Timeline(PurchaseInvoice invoice, List<ApprovalRequest> requests, Dictionary<string, string> names)
    {
        var items = new List<PurchaseTimelineItemDto> { new("Created", Utc(invoice.CreatedAt), Name(names, invoice.CreatedBy), null) };
        // Confirming and cancelling also touch UpdatedAt, so it means an edit only while the invoice is a draft.
        if (invoice.Status == PurchaseInvoiceStatus.Draft && invoice.UpdatedAt is { } editedAt)
            items.Add(new PurchaseTimelineItemDto("Edited", Utc(editedAt), Name(names, invoice.UpdatedBy), null));
        if (invoice.ConfirmedAt is { } confirmedAt)
            items.Add(new PurchaseTimelineItemDto("Confirmed", Utc(confirmedAt), Name(names, invoice.ConfirmedBy), null));
        foreach (var request in requests.Where(r => r.Status != ApprovalStatus.Withdrawn))
        {
            items.Add(new PurchaseTimelineItemDto("CancelRequested", Utc(request.CreatedAt), Name(names, request.CreatedBy), request.Reason));
            if (request is { Status: ApprovalStatus.Rejected, DecidedAt: { } decidedAt })
                items.Add(new PurchaseTimelineItemDto("CancelRejected", Utc(decidedAt), Name(names, request.DecidedBy), request.DecisionReason));
        }
        if (invoice.CancelledAt is { } cancelledAt)
            items.Add(new PurchaseTimelineItemDto("Cancelled", Utc(cancelledAt), Name(names, invoice.CancelledBy), invoice.CancelReason));
        return [.. items.OrderBy(i => i.At)];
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
        return new PurchaseInvoiceActionsDto(
            edit is null, edit, delete is null, delete, confirm is null, confirm, cancelNow is null, cancelNow, request is null, request);
    }

    private static string? Name(Dictionary<string, string> names, string? id) => id is null ? null : names.GetValueOrDefault(id);

    private static DateTime Utc(DateTime time) => DateTime.SpecifyKind(time, DateTimeKind.Utc);
}
