using Application.Common;
using Application.CommonPagination;
using Application.DTOs.Export;
using Application.DTOs.Files;
using Application.DTOs.Purchases;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Export;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Purchases;
using Domain.Common;
using Domain.Entities.Purchases;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Printing;
using Infrastructure.Services.Inventory;
using Infrastructure.Services.Parties;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Infrastructure.Services.Purchases;

/// <inheritdoc cref="IPurchaseReturnReadService" />
public sealed class PurchaseReturnReadService(
    AppDbContext context,
    IPurchaseReturnCancellationService cancellation,
    IExportService export,
    ICurrentUserService currentUser,
    ILocalizationService localization) : IPurchaseReturnReadService
{
    private const string NotFound = "PurchaseReturn.NotFound";
    private const string FileNamePrefix = "purchase-returns";
    private const string NameSeparator = "، ";

    /// <inheritdoc />
    public async Task<Result<PagedResult<PurchaseReturnListItemDto>>> ListAsync(PurchaseReturnListQuery query, CancellationToken cancellationToken = default)
    {
        var filters = query.Filters();
        if (filters.From > filters.To)
            return Result<PagedResult<PurchaseReturnListItemDto>>.FailureKey(ErrorCodes.InvalidDateRange);

        var page = await PurchaseReturnQueries.Rows(context, PurchaseReturnQueries.Filtered(context, filters))
            .ToPagedResultAsync(query, cancellationToken);
        var warehouses = await WarehousesAsync(page.Items, cancellationToken);
        var showPrices = PurchasePrices.CanSee(currentUser);
        var items = page.Items
            .Select(r => new PurchaseReturnListItemDto(
                r.Id, r.Number, r.Date, r.InvoiceId, r.InvoiceNumber, r.SupplierName, warehouses[r.Id].ToList(),
                showPrices ? r.TotalAmount : null, r.Reason, r.Status.ToString(), r.CancelPending, r.CreatedBy))
            .ToList();
        return Result<PagedResult<PurchaseReturnListItemDto>>.Success(
            new PagedResult<PurchaseReturnListItemDto>(items, page.TotalCount, page.Page, page.PageSize));
    }

    /// <inheritdoc />
    public async Task<Result<FileDownload>> ExportAsync(PurchaseReturnExportQuery query, CancellationToken cancellationToken = default)
    {
        var filters = query.Filters();
        if (filters.From > filters.To)
            return Result<FileDownload>.FailureKey(ErrorCodes.InvalidDateRange);
        var keys = PartyQueries.Columns(query, PurchaseReturnExportColumns.All, out var unknown);
        if (unknown is not null)
            return Result<FileDownload>.FailureKey("Export.UnknownColumn", HttpStatusCode.BadRequest, unknown);
        if (!PurchasePrices.CanSee(currentUser))
            keys.Remove(PurchaseReturnExportColumns.Total);

        var ids = PartyQueries.Ids(query);
        var returns = PurchaseReturnQueries.Filtered(context, filters);
        var rowsQuery = ids.Count > 0
            ? PurchaseReturnQueries.Rows(context, returns.Where(d => ids.Contains(d.Return.Id)))
            : PartyQueries.PageOf(PurchaseReturnQueries.Rows(context, returns), query);
        // One row past the limit is enough for the export service to refuse (D45).
        var rows = await rowsQuery.Take(ExportLimits.MaxRows + 1).ToListAsync(cancellationToken);
        var warehouses = await WarehousesAsync(rows, cancellationToken);

        var table = new ExportTable(
            localization.Resolve("PurchaseReturns.Title"),
            FileNamePrefix,
            keys.Select(key => new ExportColumn(localization.Resolve($"PurchaseReturns.Column.{key}"), KindOf(key))).ToList(),
            rows.Select(row => (IReadOnlyList<object?>)keys.Select(key => Cell(row, warehouses, key)).ToList()).ToList(),
            await PurchaseExportFilters.ListAsync(context, localization, filters.Search,
                filters.Status is { } status ? StatusText(status) : null,
                filters.SupplierId, filters.WarehouseId, filters.From, filters.To, cancellationToken));
        return await export.ExportAsync(table, query.Format, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<PurchaseReturnDetailsDto>> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var found = await context.PurchaseReturns
            .AsNoTracking()
            .AsSplitQuery()
            .Include(r => r.PurchaseInvoice).ThenInclude(i => i.Supplier)
            .Include(r => r.Lines).ThenInclude(l => l.InvoiceLine).ThenInclude(l => l.Product)
            .Include(r => r.Lines).ThenInclude(l => l.Warehouse)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (found is null)
            return Result<PurchaseReturnDetailsDto>.FailureKey(NotFound, HttpStatusCode.NotFound);

        var history = await PurchaseHistory.LoadAsync(
            context, id, PurchaseStamps.Of(found), ApprovalType.PurchaseReturnCancel, JournalSourceType.PurchaseReturn, cancellationToken);
        var showCost = PurchaseReturnService.CanSeeCost(currentUser);
        var showPrices = PurchasePrices.CanSee(currentUser);
        var supplier = found.PurchaseInvoice.Supplier;
        return Result<PurchaseReturnDetailsDto>.Success(new PurchaseReturnDetailsDto(
            id,
            found.Number,
            found.PurchaseInvoiceId,
            found.PurchaseInvoice.Number!,
            new PurchaseSupplierDto(supplier.Id, supplier.Name, supplier.Phone, supplier.IsActive),
            DateOnly.FromDateTime(CompanyClock.ToLocal(found.ConfirmedAt ?? found.CreatedAt)),
            found.Status.ToString(),
            found.Reason,
            showPrices ? found.NetAmount : null,
            showPrices ? found.VatAmount : null,
            showPrices ? found.TotalAmount : null,
            showCost ? found.CostDifference : null,
            found.CancelReason,
            history.CancelPending,
            LineDtos(found, showCost, showPrices),
            history.Entries,
            history.Timeline,
            await ActionsAsync(found, history.CancelPending is not null, cancellationToken),
            RowVersions.ToText(found.RowVersion)));
    }

    /// <inheritdoc />
    public async Task<Result<PurchaseReturnSlipDto>> SlipAsync(int id, int warehouseId, CancellationToken cancellationToken = default)
    {
        // The same answer whether it doesn't exist or isn't theirs, so nothing is learned from it.
        if (!currentUser.HasPermission(PurchasesPermissions.ReturnsView)
            && !await context.WarehouseKeepers.KeepsAsync(warehouseId, currentUser.RequireUserId(), cancellationToken))
            return Result<PurchaseReturnSlipDto>.FailureKey(NotFound, HttpStatusCode.NotFound);

        var language = localization.CurrentLanguage;
        // Nothing leaves for a draft, so it has no slip.
        var head = await context.PurchaseReturns
            .AsNoTracking()
            .Where(r => r.Id == id && r.Status != PurchaseReturnStatus.Draft && r.Lines.Any(l => l.WarehouseId == warehouseId))
            .Select(r => new
            {
                r.Number,
                Supplier = r.PurchaseInvoice.Supplier.Name,
                InvoiceNumber = r.PurchaseInvoice.Number,
                r.Reason,
                r.ConfirmedAt,
                ConfirmedBy = context.Users.Where(u => u.Id == r.ConfirmedBy).Select(u => u.FullName).FirstOrDefault(),
                r.Status,
                Warehouse = context.Warehouses.Where(w => w.Id == warehouseId).Select(w => new { w.NameAr, w.NameEn }).First()
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (head is null)
            return Result<PurchaseReturnSlipDto>.FailureKey(NotFound, HttpStatusCode.NotFound);

        var rows = await context.PurchaseReturnLines
            .AsNoTracking()
            .Where(l => l.PurchaseReturnId == id && l.WarehouseId == warehouseId)
            .OrderBy(l => l.PurchaseInvoiceLineId)
            .Select(l => new { l.InvoiceLine.ProductId, l.InvoiceLine.Product.Code, l.InvoiceLine.Product.NameAr, l.InvoiceLine.Product.NameEn, l.Quantity })
            .ToListAsync(cancellationToken);
        // The keeper counts products, not invoice lines.
        var lines = rows
            .GroupBy(r => r.ProductId)
            .Select(g => new PurchaseReceiptSlipLineDto(g.Key, g.First().Code, LocalizedNames.Pick(g.First().NameAr, g.First().NameEn, language), g.Sum(r => r.Quantity)))
            .ToList();
        return Result<PurchaseReturnSlipDto>.Success(new PurchaseReturnSlipDto(
            id, head.Number!, warehouseId, LocalizedNames.Pick(head.Warehouse.NameAr, head.Warehouse.NameEn, language),
            head.Supplier, head.InvoiceNumber!, head.Reason, PurchaseHistory.Utc(head.ConfirmedAt!.Value), head.ConfirmedBy,
            head.Status == PurchaseReturnStatus.Cancelled, lines.Sum(l => l.Quantity), lines));
    }

    private List<PurchaseReturnLineDto> LineDtos(PurchaseReturn found, bool showCost, bool showPrices)
    {
        var language = localization.CurrentLanguage;
        return found.Lines
            .GroupBy(l => l.PurchaseInvoiceLineId)
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var line = g.First().InvoiceLine;
                return new PurchaseReturnLineDto(
                    line.Id, line.ProductId, line.Product.Code, LocalizedNames.Pick(line.Product.NameAr, line.Product.NameEn, language),
                    g.Sum(l => l.Quantity), showPrices ? PurchaseTotals.UnitCost(line.NetAmount, line.Quantity) : null,
                    showPrices ? g.Sum(l => l.NetAmount) : null,
                    g.OrderBy(l => l.WarehouseId)
                        .Select(l => new PurchaseReturnShareDto(
                            l.WarehouseId, LocalizedNames.Pick(l.Warehouse.NameAr, l.Warehouse.NameEn, language), l.Quantity, showCost ? l.UnitCost : null))
                        .ToList());
            })
            .ToList();
    }

    private async Task<PurchaseReturnActionsDto> ActionsAsync(PurchaseReturn found, bool cancelPending, CancellationToken cancellationToken)
    {
        var isDraft = found.Status == PurchaseReturnStatus.Draft;
        var draftOnly = isDraft ? null : localization.Resolve("PurchaseReturn.NotDraft");

        var confirm = draftOnly;
        if (isDraft)
        {
            var shares = found.Lines.ConvertAll(l => new ReturnShare(l.PurchaseInvoiceLineId, l.WarehouseId, l.Quantity));
            var (refusal, _) = await PurchaseReturnChecks.CheckAsync(
                context, localization.CurrentLanguage, found.PurchaseInvoiceId, shares, cancellationToken);
            confirm = refusal is null ? null : localization.Resolve(refusal.Key, refusal.Args);
        }

        string? cancel;
        if (cancelPending)
            cancel = localization.Resolve(PurchaseReturnCancellationService.CancelPending);
        else
            cancel = (await cancellation.RefusalsAsync([found.Id], cancellationToken))[found.Id] is { } refused
                ? localization.Resolve(refused.MessageKey, refused.Args)
                : null;

        string? Reason(string permission, string? reason)
            => currentUser.HasPermission(permission) ? reason : localization.Resolve(ErrorCodes.PermissionDenied);
        var edit = Reason(PurchasesPermissions.ReturnsUpdate, draftOnly);
        var delete = Reason(PurchasesPermissions.ReturnsDelete, draftOnly);
        // Confirming a saved draft is an update with «confirm», so it needs both.
        confirm = Reason(PurchasesPermissions.ReturnsUpdate, Reason(PurchasesPermissions.ReturnsConfirm, confirm));
        var cancelNow = Reason(PurchasesPermissions.ReturnsApprove, cancel);
        var request = Reason(PurchasesPermissions.ReturnsUpdate, cancel);
        return new PurchaseReturnActionsDto(
            edit is null, edit, delete is null, delete, confirm is null, confirm, cancelNow is null, cancelNow, request is null, request);
    }

    /// <summary>The names of the warehouses each return of the page leaves, in one query.</summary>
    private async Task<ILookup<int, string>> WarehousesAsync(IReadOnlyCollection<PurchaseReturnRow> rows, CancellationToken cancellationToken)
    {
        var ids = rows.Select(r => r.Id).ToList();
        var found = await context.PurchaseReturnLines
            .Where(l => ids.Contains(l.PurchaseReturnId))
            .Select(l => new { l.PurchaseReturnId, l.WarehouseId, l.Warehouse.NameAr, l.Warehouse.NameEn })
            .Distinct()
            .ToListAsync(cancellationToken);
        return found.OrderBy(w => w.WarehouseId)
            .ToLookup(w => w.PurchaseReturnId, w => LocalizedNames.Pick(w.NameAr, w.NameEn, localization.CurrentLanguage));
    }

    private static ExportColumnKind KindOf(string key) => key switch
    {
        PurchaseReturnExportColumns.Date => ExportColumnKind.Date,
        PurchaseReturnExportColumns.Total => ExportColumnKind.Money,
        _ => ExportColumnKind.Text
    };

    private object? Cell(PurchaseReturnRow row, ILookup<int, string> warehouses, string key) => key switch
    {
        PurchaseReturnExportColumns.Number => row.Number,
        PurchaseReturnExportColumns.Date => row.Date,
        PurchaseReturnExportColumns.Invoice => row.InvoiceNumber,
        PurchaseReturnExportColumns.Supplier => row.SupplierName,
        PurchaseReturnExportColumns.Warehouses => string.Join(NameSeparator, warehouses[row.Id]),
        PurchaseReturnExportColumns.Total => row.TotalAmount,
        PurchaseReturnExportColumns.Reason => row.Reason,
        PurchaseReturnExportColumns.Status => StatusText(row.CancelPending ? PurchaseReturnStatusFilter.CancelPending : FilterOf(row.Status)),
        PurchaseReturnExportColumns.CreatedBy => row.CreatedBy,
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, "Unknown export column.")
    };

    private static PurchaseReturnStatusFilter FilterOf(PurchaseReturnStatus status) => status switch
    {
        PurchaseReturnStatus.Draft => PurchaseReturnStatusFilter.Draft,
        PurchaseReturnStatus.Confirmed => PurchaseReturnStatusFilter.Confirmed,
        PurchaseReturnStatus.Cancelled => PurchaseReturnStatusFilter.Cancelled,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown purchase return status.")
    };

    private string StatusText(PurchaseReturnStatusFilter status) => localization.Resolve($"PurchaseReturns.Status.{status}");
}
