using Application.Common;
using Application.CommonPagination;
using Application.DTOs.Audit;
using Application.DTOs.Authorization;
using Application.DTOs.Export;
using Application.DTOs.Files;
using Application.DTOs.Purchases;
using Application.Services.contract.AuditTrail;
using Application.Services.contract.Export;
using Application.Services.contract.Import;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Purchases;
using Domain.Common;
using Domain.Entities;
using Domain.Entities.Purchases;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Printing;
using Infrastructure.Services.Parties;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Net;

namespace Infrastructure.Services.Purchases;

/// <inheritdoc cref="IPurchaseInvoiceService" />
public sealed class PurchaseInvoiceService(
    AppDbContext context,
    IExportService export,
    IImportService import,
    IAuditTrail auditTrail,
    ILocalizationService localization,
    TimeProvider timeProvider) : IPurchaseInvoiceService
{
    private const string NotFound = "Purchase.NotFound";
    private const string NotDraft = "Purchase.NotDraft";
    private const string Saved = "Purchase.Saved";
    private const string Deleted = "Purchase.Deleted";
    private const string FileNamePrefix = "purchase-invoices";
    private const string NameSeparator = "، ";
    private const string DateFormat = "yyyy-MM-dd";

    /// <inheritdoc />
    public async Task<Result<PurchaseInvoiceListDto>> ListAsync(PurchaseInvoiceListQuery query, CancellationToken cancellationToken = default)
    {
        var filters = query.Filters();
        if (IsRangeInvalid(filters))
            return Result<PurchaseInvoiceListDto>.FailureKey(ErrorCodes.InvalidDateRange);

        var page = await PurchaseInvoiceQueries.Rows(context, PurchaseInvoiceQueries.Filtered(context, filters))
            .ToPagedResultAsync(query, cancellationToken);
        var warehouses = await WarehousesAsync(page.Items, cancellationToken);
        var items = page.Items
            .Select(r => new PurchaseInvoiceListItemDto(
                r.Id, r.Number, r.SupplierId, r.SupplierName, r.SupplierInvoiceNumber, r.Date, r.TotalAmount,
                warehouses[r.Id].ToList(), r.Status.ToString(), r.CancelPending, r.LastChangeBy,
                DateTime.SpecifyKind(r.LastChangeAt, DateTimeKind.Utc)))
            .ToList();

        return Result<PurchaseInvoiceListDto>.Success(new PurchaseInvoiceListDto(
            new PagedResult<PurchaseInvoiceListItemDto>(items, page.TotalCount, page.Page, page.PageSize),
            await SummaryAsync(filters, cancellationToken)));
    }

    /// <inheritdoc />
    public async Task<Result<FileDownload>> ExportAsync(PurchaseInvoiceExportQuery query, CancellationToken cancellationToken = default)
    {
        var filters = query.Filters();
        if (IsRangeInvalid(filters))
            return Result<FileDownload>.FailureKey(ErrorCodes.InvalidDateRange);
        var keys = PartyQueries.Columns(query, PurchaseInvoiceExportColumns.All, out var unknown);
        if (unknown is not null)
            return Result<FileDownload>.FailureKey("Export.UnknownColumn", HttpStatusCode.BadRequest, unknown);

        var ids = PartyQueries.Ids(query);
        var invoices = PurchaseInvoiceQueries.Filtered(context, filters);
        var rowsQuery = ids.Count > 0
            ? PurchaseInvoiceQueries.Rows(context, invoices.Where(d => ids.Contains(d.Invoice.Id)))
            : PartyQueries.PageOf(PurchaseInvoiceQueries.Rows(context, invoices), query);
        // One row past the limit is enough for the export service to refuse (D45).
        var rows = await rowsQuery.Take(ExportLimits.MaxRows + 1).ToListAsync(cancellationToken);
        var warehouses = await WarehousesAsync(rows, cancellationToken);

        var table = new ExportTable(
            localization.Resolve("Purchases.Title"),
            FileNamePrefix,
            keys.Select(key => new ExportColumn(ColumnText(key), KindOf(key))).ToList(),
            rows.Select(row => (IReadOnlyList<object?>)keys.Select(key => Cell(row, warehouses, key)).ToList()).ToList(),
            await ExportFiltersAsync(filters, cancellationToken));
        return await export.ExportAsync(table, query.Format, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> CreateAsync(SavePurchaseInvoiceRequest request, CancellationToken cancellationToken = default)
    {
        if (await CheckAsync(request, currentSupplierId: null, cancellationToken) is { } failure)
            return failure;

        var invoice = new PurchaseInvoice { Status = PurchaseInvoiceStatus.Draft };
        Apply(invoice, request);
        context.PurchaseInvoices.Add(invoice);
        await context.SaveChangesAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey(Saved, new CreatedIdDto(invoice.Id), HttpStatusCode.Created);
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> UpdateAsync(int id, UpdatePurchaseInvoiceRequest request, CancellationToken cancellationToken = default)
    {
        if (!RowVersions.TryRead(request.RowVersion, out var rowVersion))
            return Result<CreatedIdDto>.ValidationFailure(new Dictionary<string, string[]> { ["rowVersion"] = [ErrorCodes.InvalidBody] });

        var invoice = await context.PurchaseInvoices.Include(i => i.Lines).FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
        if (invoice is null)
            return Result<CreatedIdDto>.FailureKey(NotFound, HttpStatusCode.NotFound);
        if (invoice.Status != PurchaseInvoiceStatus.Draft)
            return Result<CreatedIdDto>.FailureKey(NotDraft, HttpStatusCode.Conflict);
        if (await CheckAsync(request, invoice.SupplierId, cancellationToken) is { } failure)
            return failure;

        var before = (invoice.SupplierId, Lines: invoice.Lines.Count, Total: invoice.TotalAmount);
        context.Entry(invoice).Property(i => i.RowVersion).OriginalValue = rowVersion;
        context.PurchaseInvoiceLines.RemoveRange(invoice.Lines);
        Apply(invoice, request);
        // The row is written even when only the lines change, so its version guards those too.
        invoice.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;
        await RecordContentChangeAsync(invoice, before, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey(Saved, new CreatedIdDto(id));
    }

    /// <inheritdoc />
    public async Task<Result<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var invoice = await context.PurchaseInvoices.Include(i => i.Lines).Include(i => i.Supplier)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
        if (invoice is null)
            return Result<bool>.FailureKey(NotFound, HttpStatusCode.NotFound);
        if (invoice.Status != PurchaseInvoiceStatus.Draft)
            return Result<bool>.FailureKey(NotDraft, HttpStatusCode.Conflict);

        // A draft has no number, so the log names its supplier.
        auditTrail.Record(new AuditEvent(
            AuditAreas.Purchases, "Audit.PurchaseDraftDeleted", nameof(PurchaseInvoice), IdText(id), invoice.Supplier.Name,
            Changes: [new AuditFieldChange(nameof(PurchaseInvoice.TotalAmount), MoneyText(invoice.TotalAmount), null)]));
        context.PurchaseInvoiceLines.RemoveRange(invoice.Lines);
        context.PurchaseInvoices.Remove(invoice);
        await context.SaveChangesAsync(cancellationToken);
        return Result<bool>.SuccessKey(Deleted, true);
    }

    /// <inheritdoc />
    public async Task<Result<SupplierNumberUseDto?>> SupplierNumberAsync(
        int supplierId, string? number, int? exceptId, CancellationToken cancellationToken = default)
    {
        if (PartyQueries.Clean(number) is not { } clean)
            return Result<SupplierNumberUseDto?>.Success(null, HttpStatusCode.OK);

        var use = await PurchaseInvoiceQueries.Dated(context.PurchaseInvoices.AsNoTracking().Where(i =>
                i.SupplierId == supplierId && i.SupplierInvoiceNumber == clean
                && i.Status != PurchaseInvoiceStatus.Cancelled && i.Id != exceptId))
            .OrderByDescending(d => d.Invoice.Id)
            .Select(d => new { d.Invoice.Id, d.Invoice.Number, d.Date, d.Invoice.Status })
            .FirstOrDefaultAsync(cancellationToken);
        return Result<SupplierNumberUseDto?>.Success(
            use is null ? null : new SupplierNumberUseDto(use.Id, use.Number, use.Date, use.Status.ToString()), HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<LastPurchasePriceDto>>> LastPricesAsync(string? productIds, CancellationToken cancellationToken = default)
    {
        var ids = PartyQueries.Ids(productIds).Distinct().ToList();
        if (ids.Count > PurchaseInvoice.MaxLines)
            return Result<IReadOnlyList<LastPurchasePriceDto>>.FailureKey(PurchaseDraftRules.TooManyLines, HttpStatusCode.BadRequest, PurchaseInvoice.MaxLines);
        if (ids.Count == 0)
            return Result<IReadOnlyList<LastPurchasePriceDto>>.Success([]);

        var rows = await PurchaseInvoiceQueries.LastPrices(context, ids).ToListAsync(cancellationToken);
        IReadOnlyList<LastPurchasePriceDto> prices = rows
            .Where(r => r.ConfirmedAt is not null)
            .Select(r => new LastPurchasePriceDto(r.ProductId, r.UnitPrice!.Value, DateOnly.FromDateTime(CompanyClock.ToLocal(r.ConfirmedAt!.Value))))
            .ToList();
        return Result<IReadOnlyList<LastPurchasePriceDto>>.Success(prices);
    }

    /// <inheritdoc />
    public Task<Result<FileDownload>> LinesTemplateAsync(CancellationToken cancellationToken = default)
        => import.TemplateAsync(LinesDefinition(), cancellationToken);

    /// <inheritdoc />
    public async Task<Result<PurchaseLinesImportDto>> ReadLinesAsync(AttachmentUpload file, CancellationToken cancellationToken = default)
    {
        var definition = LinesDefinition();
        var preview = await import.PreviewAsync(definition, file, cancellationToken);
        if (!preview.IsSuccess)
            return Result<PurchaseLinesImportDto>.FailureFrom(preview);
        return preview.Data!.Rows.Count > PurchaseInvoice.MaxLines
            ? Result<PurchaseLinesImportDto>.FailureKey(PurchaseDraftRules.TooManyLines, HttpStatusCode.BadRequest, PurchaseInvoice.MaxLines)
            : Result<PurchaseLinesImportDto>.Success(new PurchaseLinesImportDto(preview.Data, definition.Lines));
    }

    private PurchaseLineImportDefinition LinesDefinition() => new(context, localization.CurrentLanguage);

    /// <summary>The first thing wrong with the draft, or null.</summary>
    private async Task<Result<CreatedIdDto>?> CheckAsync(
        SavePurchaseInvoiceRequest request, int? currentSupplierId, CancellationToken cancellationToken)
    {
        if (request.Lines is not { Count: > 0 })
            return Result<CreatedIdDto>.FailureKey(PurchaseDraftRules.NoLines);
        if (request.Lines.Count > PurchaseInvoice.MaxLines)
            return Result<CreatedIdDto>.FailureKey(PurchaseDraftRules.TooManyLines, HttpStatusCode.BadRequest, PurchaseInvoice.MaxLines);
        if (PurchaseDraftRules.Errors(request, DateOnly.FromDateTime(CompanyClock.Now(timeProvider))) is { } errors)
            return Result<CreatedIdDto>.ValidationFailure(errors);

        var supplier = await context.Suppliers
            .Where(s => s.Id == request.SupplierId)
            .Select(s => new { s.Name, s.IsActive })
            .FirstOrDefaultAsync(cancellationToken);
        if (supplier is null)
            return Result<CreatedIdDto>.FailureKey("Supplier.NotFound", HttpStatusCode.NotFound);
        if (!supplier.IsActive && request.SupplierId != currentSupplierId)
            return Result<CreatedIdDto>.FailureKey("Supplier.Inactive", HttpStatusCode.Conflict, supplier.Name);

        var ids = request.Lines.Select(l => l.ProductId!.Value).Distinct().ToList();
        var products = await context.Products
            .Where(p => ids.Contains(p.Id))
            .Select(p => new { p.Id, p.NameAr, p.NameEn, p.IsActive })
            .ToListAsync(cancellationToken);
        if (products.Count != ids.Count)
            return Result<CreatedIdDto>.FailureKey("Product.NotFound", HttpStatusCode.NotFound);
        return products.Find(p => !p.IsActive) is { } inactive
            ? Result<CreatedIdDto>.FailureKey("Product.Inactive", HttpStatusCode.Conflict,
                LocalizedNames.Pick(inactive.NameAr, inactive.NameEn, localization.CurrentLanguage))
            : null;
    }

    /// <summary>Writes the request on the draft with every amount computed; the caller removes the old lines.</summary>
    private static void Apply(PurchaseInvoice invoice, SavePurchaseInvoiceRequest request)
    {
        var totals = PurchaseTotals.Calculate(
            PurchaseDraftRules.Inputs(request), request.DiscountType, request.DiscountValue, request.VatRate!.Value);

        invoice.SupplierId = request.SupplierId!.Value;
        invoice.SupplierInvoiceNumber = PartyQueries.Clean(request.SupplierInvoiceNumber);
        invoice.SupplierInvoiceDate = request.SupplierInvoiceDate;
        invoice.DiscountType = request.DiscountType;
        invoice.DiscountValue = request.DiscountValue;
        invoice.VatRate = request.VatRate.Value;
        invoice.Note = PartyQueries.Clean(request.Note);
        invoice.LinesTotal = totals.LinesTotal;
        invoice.DiscountAmount = totals.DiscountAmount;
        invoice.NetAmount = totals.NetAmount;
        invoice.VatAmount = totals.VatAmount;
        invoice.TotalAmount = totals.TotalAmount;
        invoice.Lines = request.Lines
            .Select((line, i) => new PurchaseInvoiceLine
            {
                ProductId = line.ProductId!.Value,
                Quantity = line.Quantity!.Value,
                UnitPrice = line.UnitPrice!.Value,
                DiscountType = line.DiscountType,
                DiscountValue = line.DiscountValue,
                DiscountAmount = totals.Lines[i].DiscountAmount,
                LineTotal = totals.Lines[i].LineTotal,
                NetAmount = totals.Lines[i].NetAmount
            })
            .ToList();
    }

    /// <summary>Logs what the column diff can't say: the supplier by name, how many lines, and the total. Nothing when none changed.</summary>
    private async Task RecordContentChangeAsync(
        PurchaseInvoice invoice, (int SupplierId, int Lines, decimal Total) before, CancellationToken cancellationToken)
    {
        var names = await context.Suppliers
            .Where(s => s.Id == before.SupplierId || s.Id == invoice.SupplierId)
            .ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);
        var changes = new List<AuditFieldChange>();
        if (before.SupplierId != invoice.SupplierId)
            changes.Add(new AuditFieldChange(nameof(PurchaseInvoice.Supplier), names[before.SupplierId], names[invoice.SupplierId]));
        if (before.Lines != invoice.Lines.Count)
            changes.Add(new AuditFieldChange(nameof(PurchaseInvoice.Lines), IdText(before.Lines), IdText(invoice.Lines.Count)));
        if (before.Total != invoice.TotalAmount)
            changes.Add(new AuditFieldChange(nameof(PurchaseInvoice.TotalAmount), MoneyText(before.Total), MoneyText(invoice.TotalAmount)));
        if (changes.Count > 0)
            auditTrail.Record(new AuditEvent(AuditAreas.Purchases, "Audit.PurchaseDraftEdited", nameof(PurchaseInvoice),
                IdText(invoice.Id), names[invoice.SupplierId], Changes: changes));
    }

    /// <summary>The tiles; the total of the confirmed ones leaves out those waiting for a cancellation, like their count.</summary>
    private async Task<PurchaseInvoiceSummaryDto> SummaryAsync(PurchaseInvoiceFilters filters, CancellationToken cancellationToken)
    {
        var invoices = PurchaseInvoiceQueries.Filtered(context, filters with { Search = null, Status = null });
        var byStatus = await invoices
            .GroupBy(d => d.Invoice.Status)
            .Select(g => new { Status = g.Key, Count = g.Count(), Total = g.Sum(d => d.Invoice.TotalAmount) })
            .ToDictionaryAsync(g => g.Status, g => (g.Count, g.Total), cancellationToken);
        var pending = await PurchaseInvoiceQueries.WithStatus(context, invoices, PurchaseInvoiceStatusFilter.CancelPending)
            .Select(d => d.Invoice.TotalAmount)
            .ToListAsync(cancellationToken);

        var draft = byStatus.GetValueOrDefault(PurchaseInvoiceStatus.Draft);
        var confirmed = byStatus.GetValueOrDefault(PurchaseInvoiceStatus.Confirmed);
        return new PurchaseInvoiceSummaryDto(
            new PurchaseCountTotalDto(draft.Count, draft.Total),
            new PurchaseCountTotalDto(confirmed.Count - pending.Count, confirmed.Total - pending.Sum()),
            new PurchaseCountDto(pending.Count),
            new PurchaseCountDto(byStatus.GetValueOrDefault(PurchaseInvoiceStatus.Cancelled).Count));
    }

    /// <summary>The names of the warehouses that received each invoice of the page, in one query.</summary>
    private async Task<ILookup<int, string>> WarehousesAsync(IReadOnlyCollection<PurchaseInvoiceRow> rows, CancellationToken cancellationToken)
    {
        var ids = rows.Where(r => r.Status != PurchaseInvoiceStatus.Draft).Select(r => r.Id).ToList();
        if (ids.Count == 0)
            return Enumerable.Empty<int>().ToLookup(id => id, _ => string.Empty);

        var found = await context.PurchaseInvoiceReceipts
            .Where(r => ids.Contains(r.Line.PurchaseInvoiceId))
            .Select(r => new { r.Line.PurchaseInvoiceId, r.WarehouseId, r.Warehouse.NameAr, r.Warehouse.NameEn })
            .Distinct()
            .ToListAsync(cancellationToken);
        return found.OrderBy(w => w.WarehouseId)
            .ToLookup(w => w.PurchaseInvoiceId, w => LocalizedNames.Pick(w.NameAr, w.NameEn, localization.CurrentLanguage));
    }

    private static bool IsRangeInvalid(PurchaseInvoiceFilters filters) => filters.From > filters.To;

    private string ColumnText(string key) => localization.Resolve($"Purchases.Column.{key}");

    private static ExportColumnKind KindOf(string key) => key switch
    {
        PurchaseInvoiceExportColumns.Date => ExportColumnKind.Date,
        PurchaseInvoiceExportColumns.Total => ExportColumnKind.Money,
        PurchaseInvoiceExportColumns.LastChange => ExportColumnKind.DateTime,
        _ => ExportColumnKind.Text
    };

    private object? Cell(PurchaseInvoiceRow row, ILookup<int, string> warehouses, string key) => key switch
    {
        PurchaseInvoiceExportColumns.Number => row.Number,
        PurchaseInvoiceExportColumns.Supplier => row.SupplierName,
        PurchaseInvoiceExportColumns.SupplierInvoiceNumber => row.SupplierInvoiceNumber,
        PurchaseInvoiceExportColumns.Date => row.Date,
        PurchaseInvoiceExportColumns.Total => row.TotalAmount,
        PurchaseInvoiceExportColumns.Warehouses => string.Join(NameSeparator, warehouses[row.Id]),
        PurchaseInvoiceExportColumns.Status => StatusText(row.CancelPending ? PurchaseInvoiceStatusFilter.CancelPending : FilterOf(row.Status)),
        PurchaseInvoiceExportColumns.LastChange => row.LastChangeAt,
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, "Unknown export column.")
    };

    private static PurchaseInvoiceStatusFilter FilterOf(PurchaseInvoiceStatus status) => status switch
    {
        PurchaseInvoiceStatus.Draft => PurchaseInvoiceStatusFilter.Draft,
        PurchaseInvoiceStatus.Confirmed => PurchaseInvoiceStatusFilter.Confirmed,
        PurchaseInvoiceStatus.Cancelled => PurchaseInvoiceStatusFilter.Cancelled,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown purchase invoice status.")
    };

    private string StatusText(PurchaseInvoiceStatusFilter status) => localization.Resolve($"Purchases.Status.{status}");

    /// <summary>The filters printed above the table.</summary>
    private async Task<IReadOnlyList<ExportFilter>> ExportFiltersAsync(PurchaseInvoiceFilters filters, CancellationToken cancellationToken)
    {
        var list = new List<ExportFilter>();
        if (PartyQueries.Clean(filters.Search) is { } search)
            list.Add(new ExportFilter(localization.Resolve("Parties.Filter.Search"), search));
        if (filters.Status is { } status)
            list.Add(new ExportFilter(ColumnText(PurchaseInvoiceExportColumns.Status), StatusText(status)));
        if (filters.SupplierId is { } supplierId
            && await context.Suppliers.Where(s => s.Id == supplierId).Select(s => s.Name).FirstOrDefaultAsync(cancellationToken) is { } supplier)
            list.Add(new ExportFilter(ColumnText(PurchaseInvoiceExportColumns.Supplier), supplier));
        if (filters.WarehouseId is { } warehouseId
            && await context.Warehouses.Where(w => w.Id == warehouseId).Select(w => new { w.NameAr, w.NameEn })
                .FirstOrDefaultAsync(cancellationToken) is { } warehouse)
            list.Add(new ExportFilter(ColumnText(PurchaseInvoiceExportColumns.Warehouses),
                LocalizedNames.Pick(warehouse.NameAr, warehouse.NameEn, localization.CurrentLanguage)));
        if (filters.From is { } from)
            list.Add(new ExportFilter(localization.Resolve("ChangeLog.Filter.From"), from.ToString(DateFormat, CultureInfo.InvariantCulture)));
        if (filters.To is { } to)
            list.Add(new ExportFilter(localization.Resolve("ChangeLog.Filter.To"), to.ToString(DateFormat, CultureInfo.InvariantCulture)));
        return list;
    }

    private static string IdText(int number) => number.ToString(CultureInfo.InvariantCulture);

    private static string MoneyText(decimal amount) => amount.ToString("N2", CultureInfo.InvariantCulture);
}
