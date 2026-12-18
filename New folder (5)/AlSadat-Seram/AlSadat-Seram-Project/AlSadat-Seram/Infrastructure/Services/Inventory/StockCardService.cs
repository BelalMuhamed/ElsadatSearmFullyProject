using Application.Common;
using Application.CommonPagination;
using Application.DTOs.Export;
using Application.DTOs.Files;
using Application.DTOs.Inventory;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Export;
using Application.Services.contract.Inventory;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Printing;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Net;

namespace Infrastructure.Services.Inventory;

/// <summary>Reads the stock card from <c>StockMovements</c> (contract M4 §2.5).</summary>
public sealed class StockCardService(
    AppDbContext context,
    ICurrentUserService currentUser,
    ILocalizationService localization,
    IExportService export,
    IDocumentPrinter printer,
    TimeProvider timeProvider) : IStockCardService
{
    private const string FileNamePrefix = "stock-card";
    private const string DayFormat = "yyyy-MM-dd";
    private const string JournalEntryKind = "JournalEntry";

    /// <inheritdoc />
    public async Task<Result<StockCardDto>> GetAsync(StockCardQuery query, CancellationToken cancellationToken = default)
    {
        var scope = await ScopeAsync(query, cancellationToken);
        if (!scope.IsSuccess)
            return Result<StockCardDto>.FailureFrom(scope);

        var s = scope.Data!;
        var count = await PeriodMovements(s).CountAsync(cancellationToken);
        var lines = await LinesAsync(s, (query.Page - 1) * query.PageSize, query.PageSize, cancellationToken);
        return Result<StockCardDto>.Success(new StockCardDto(
            s.Opening, s.Closing, new PagedResult<StockCardLineDto>(lines, count, query.Page, query.PageSize)));
    }

    /// <inheritdoc />
    public async Task<Result<FileDownload>> PrintAsync(StockCardPrintQuery query, CancellationToken cancellationToken = default)
    {
        var scope = await ScopeAsync(query, cancellationToken);
        if (!scope.IsSuccess)
            return Result<FileDownload>.FailureFrom(scope);

        var s = scope.Data!;
        if (await PeriodMovements(s).CountAsync(cancellationToken) > ExportLimits.MaxRows)
            return Result<FileDownload>.FailureKey("Export.TooManyRows");

        var lines = await LinesAsync(s, 0, ExportLimits.MaxRows, cancellationToken);
        var labels = new StockCardLabels(
            $"{localization.Resolve("StockCard.Filter.Product")}: {s.ProductCode} {s.ProductName}",
            $"{localization.Resolve("StockCard.Filter.Warehouse")}: {s.WarehouseName}",
            $"{localization.Resolve("Statement.Filter.Period")}: {PeriodText(s)}",
            localization.Resolve("Statement.OpeningBalance"),
            localization.Resolve("Statement.ClosingBalance"),
            StockCardDocument.Keys.ToDictionary(k => k, k => localization.Resolve($"StockCard.Column.{k}")));

        var file = await printer.PrintAsync(
            new PrintJob(PrintTemplate.StockCard, DocumentType.StockCard, s.ProductId, s.ProductCode, PaperSize.A4),
            printContext => new StockCardDocument(printContext, s.Opening, s.Closing, lines, labels),
            cancellationToken);
        return Result<FileDownload>.Success(file);
    }

    /// <inheritdoc />
    public async Task<Result<FileDownload>> ExportAsync(StockCardExportQuery query, CancellationToken cancellationToken = default)
    {
        var keys = (query.Columns ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (keys.Count == 0)
            keys = [.. StockCardColumns.All];
        if (keys.FirstOrDefault(k => !StockCardColumns.All.Contains(k)) is { } unknown)
            return Result<FileDownload>.FailureKey("Export.UnknownColumn", HttpStatusCode.BadRequest, unknown);
        // Without ViewCost the cost column leaves the file (M4 §1.11).
        if (!currentUser.HasPermission(InventoryPermissions.StockViewCost))
            keys.Remove(StockCardColumns.UnitCost);

        var scope = await ScopeAsync(query, cancellationToken);
        if (!scope.IsSuccess)
            return Result<FileDownload>.FailureFrom(scope);

        var s = scope.Data!;
        var lines = await LinesAsync(s, 0, ExportLimits.MaxRows + 1, cancellationToken);
        var opening = localization.Resolve("Statement.OpeningBalance");
        var rows = new List<IReadOnlyList<object?>>
        {
            keys.Select(k => k switch
            {
                StockCardColumns.Type => opening,
                StockCardColumns.Balance => (object?)s.Opening,
                _ => null
            }).ToList()
        };
        rows.AddRange(lines.Select(line => (IReadOnlyList<object?>)keys.Select(k => Cell(line, k)).ToList()));

        var table = new ExportTable(
            $"{localization.Resolve("StockCard.Title")} · {s.ProductCode} {s.ProductName}",
            FileNamePrefix,
            keys.Select(Column).ToList(),
            rows,
            [
                new ExportFilter(localization.Resolve("StockCard.Filter.Product"), $"{s.ProductCode} {s.ProductName}"),
                new ExportFilter(localization.Resolve("StockCard.Filter.Warehouse"), s.WarehouseName),
                new ExportFilter(localization.Resolve("Statement.Filter.Period"), PeriodText(s))
            ]);
        return await export.ExportAsync(table, query.Format, cancellationToken);
    }

    /// <summary>The product, the warehouse, the period (default: this month up to today) and the balances around it.</summary>
    private async Task<Result<Scope>> ScopeAsync(IStockCardScope query, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(CompanyClock.Now(timeProvider));
        var from = query.From ?? new DateOnly(today.Year, today.Month, 1);
        var to = query.To ?? today;
        if (to < from)
            return Result<Scope>.FailureKey(ErrorCodes.InvalidDateRange);

        var language = localization.CurrentLanguage;
        var product = await context.Products.AsNoTracking()
            .Where(p => p.Id == query.ProductId)
            .Select(p => new { p.Id, p.Code, p.NameAr, p.NameEn })
            .FirstOrDefaultAsync(cancellationToken);
        if (product is null)
            return Result<Scope>.FailureKey("Product.NotFound", HttpStatusCode.NotFound);

        var warehouse = await context.Warehouses.AsNoTracking()
            .Where(w => w.Id == query.WarehouseId)
            .Select(w => new { w.Id, w.NameAr, w.NameEn })
            .FirstOrDefaultAsync(cancellationToken);
        if (warehouse is null)
            return Result<Scope>.FailureKey("Warehouse.NotFound", HttpStatusCode.NotFound);

        var scope = new Scope
        {
            ProductId = product.Id,
            ProductCode = product.Code,
            ProductName = LocalizedNames.Pick(product.NameAr, product.NameEn, language),
            WarehouseId = warehouse.Id,
            WarehouseName = LocalizedNames.Pick(warehouse.NameAr, warehouse.NameEn, language),
            From = from,
            To = to,
            StartUtc = CompanyClock.StartOfDayUtc(from),
            EndUtc = CompanyClock.StartOfDayUtc(to.AddDays(1))
        };
        scope.Opening = await BalanceBeforeAsync(scope, scope.StartUtc, cancellationToken);
        scope.Closing = await BalanceBeforeAsync(scope, scope.EndUtc, cancellationToken);
        return Result<Scope>.Success(scope);
    }

    /// <summary>The balance after the last movement before <paramref name="momentUtc"/>, or 0.</summary>
    private Task<decimal> BalanceBeforeAsync(Scope scope, DateTime momentUtc, CancellationToken cancellationToken)
        => Movements(scope)
            .Where(m => m.OccurredAt < momentUtc)
            .OrderByDescending(m => m.Id)
            .Select(m => m.BalanceAfter)
            .FirstOrDefaultAsync(cancellationToken);

    private IQueryable<Domain.Entities.StockMovement> Movements(Scope scope)
        => context.StockMovements.AsNoTracking().Where(m => m.ProductId == scope.ProductId && m.WarehouseId == scope.WarehouseId);

    private IQueryable<Domain.Entities.StockMovement> PeriodMovements(Scope scope)
        => Movements(scope).Where(m => m.OccurredAt >= scope.StartUtc && m.OccurredAt < scope.EndUtc);

    /// <summary>A slice of the period's lines, oldest first, with what each opens.</summary>
    private async Task<List<StockCardLineDto>> LinesAsync(Scope scope, int skip, int take, CancellationToken cancellationToken)
    {
        var language = localization.CurrentLanguage;
        var rows = await PeriodMovements(scope)
            .OrderBy(m => m.Id)
            .Skip(skip)
            .Take(take)
            .Select(m => new
            {
                m.Id,
                m.OccurredAt,
                m.Type,
                m.Quantity,
                m.UnitCost,
                m.BalanceAfter,
                m.SourceType,
                m.SourceId,
                m.SourceNumber,
                CounterpartAr = m.CounterpartWarehouse != null ? m.CounterpartWarehouse.NameAr : null,
                CounterpartEn = m.CounterpartWarehouse != null ? m.CounterpartWarehouse.NameEn : null,
                m.CreatedByName
            })
            .ToListAsync(cancellationToken);

        // The opening balance has no document: it opens its journal entry (D132's entry), found by number.
        var entryNumbers = rows.Where(r => r.SourceType is null).Select(r => r.SourceNumber).Distinct().ToList();
        var entryIds = entryNumbers.Count == 0
            ? []
            : await context.journalEntries.AsNoTracking()
                .Where(e => e.EntryNumber != null && entryNumbers.Contains(e.EntryNumber))
                .ToDictionaryAsync(e => e.EntryNumber!, e => e.Id, cancellationToken);

        var showCost = currentUser.HasPermission(InventoryPermissions.StockViewCost);
        return rows.Select(r =>
        {
            var counterpart = r.CounterpartAr is null ? null : LocalizedNames.Pick(r.CounterpartAr, r.CounterpartEn, language);
            var label = counterpart is not null && r.Type is StockMovementType.TransferIn or StockMovementType.TransferOut
                ? localization.Resolve($"StockMovement.Type.{r.Type}.From", counterpart)
                : localization.Resolve($"StockMovement.Type.{r.Type}");
            var document = r.SourceType is { } type && r.SourceId is { } id
                ? new StockCardDocumentDto(DocumentKind(type), id)
                : entryIds.TryGetValue(r.SourceNumber, out var entryId) ? new StockCardDocumentDto(JournalEntryKind, entryId) : null;
            return new StockCardLineDto(
                r.Id, DateTime.SpecifyKind(r.OccurredAt, DateTimeKind.Utc), r.Type.ToString(), label, counterpart,
                r.SourceNumber, document,
                r.Quantity > 0 ? r.Quantity : null,
                r.Quantity < 0 ? -r.Quantity : null,
                r.BalanceAfter,
                showCost ? r.UnitCost : null,
                r.CreatedByName);
        }).ToList();
    }

    /// <summary>The kind the client routes on; transfers are <c>StockTransfer</c> in the contract.</summary>
    private static string DocumentKind(DocumentType type) => type switch
    {
        DocumentType.StoreTransfer => "StockTransfer",
        _ => type.ToString()
    };

    private ExportColumn Column(string key) => new(localization.Resolve($"StockCard.Column.{key}"), key switch
    {
        StockCardColumns.OccurredAt => ExportColumnKind.DateTime,
        StockCardColumns.In or StockCardColumns.Out or StockCardColumns.Balance => ExportColumnKind.Quantity,
        StockCardColumns.UnitCost => ExportColumnKind.Money,
        _ => ExportColumnKind.Text
    });

    private static object? Cell(StockCardLineDto line, string key) => key switch
    {
        StockCardColumns.OccurredAt => line.OccurredAt,
        StockCardColumns.Type => line.TypeLabel,
        StockCardColumns.Document => line.DocumentNumber,
        StockCardColumns.In => line.In,
        StockCardColumns.Out => line.Out,
        StockCardColumns.Balance => line.Balance,
        StockCardColumns.UnitCost => line.UnitCost,
        StockCardColumns.By => line.By,
        _ => null
    };

    private string PeriodText(Scope s)
        => localization.Resolve("Statement.Period",
            s.From.ToString(DayFormat, CultureInfo.InvariantCulture), s.To.ToString(DayFormat, CultureInfo.InvariantCulture));

    private sealed class Scope
    {
        public int ProductId { get; init; }
        public string ProductCode { get; init; } = string.Empty;
        public string ProductName { get; init; } = string.Empty;
        public int WarehouseId { get; init; }
        public string WarehouseName { get; init; } = string.Empty;
        public DateOnly From { get; init; }
        public DateOnly To { get; init; }
        public DateTime StartUtc { get; init; }
        public DateTime EndUtc { get; init; }
        public decimal Opening { get; set; }
        public decimal Closing { get; set; }
    }
}
