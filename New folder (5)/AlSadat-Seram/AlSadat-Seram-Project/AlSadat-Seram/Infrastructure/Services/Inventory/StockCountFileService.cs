using Application.Common;
using Application.DTOs.Export;
using Application.DTOs.Files;
using Application.DTOs.Import;
using Application.DTOs.Inventory;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Export;
using Application.Services.contract.Import;
using Application.Services.contract.Inventory;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Printing;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Infrastructure.Services.Inventory;

/// <inheritdoc cref="IStockCountFileService" />
public sealed class StockCountFileService(
    AppDbContext context,
    IStockCountService counts,
    IImportService import,
    IExportService export,
    IDocumentPrinter printer,
    ICurrentUserService currentUser,
    ILocalizationService localization) : IStockCountFileService
{
    private const string FileNamePrefix = "stock-count";
    private const string DifferencesFileNamePrefix = "stock-count-differences";

    /// <inheritdoc />
    public async Task<Result<FileDownload>> SheetAsync(int id, CancellationToken cancellationToken = default)
    {
        var found = await counts.GetAsync(id, differencesOnly: false, cancellationToken);
        if (!found.IsSuccess)
            return Result<FileDownload>.FailureFrom(found);

        var count = found.Data!;
        var labels = new StockCountSheetLabels(
            localization.Resolve("StockCard.Filter.Warehouse"),
            localization.Resolve("StockCount.Sheet.StartedAt"),
            ColumnText(StockCountColumns.Code),
            ColumnText(StockCountColumns.Name),
            ColumnText(StockCountColumns.Counted),
            ColumnText(StockCountColumns.Note),
            localization.Resolve("StockCount.Sheet.CountedBy"));
        var file = await printer.PrintAsync(
            new PrintJob(PrintTemplate.StockCountSheet, DocumentType.StockCount, count.Id, count.Number, PaperSize.A4),
            printContext => new StockCountSheetDocument(printContext, count, labels),
            cancellationToken);
        return Result<FileDownload>.Success(file);
    }

    /// <inheritdoc />
    public async Task<Result<FileDownload>> ExportAsync(int id, StockCountExportQuery query, CancellationToken cancellationToken = default)
    {
        var keys = (query.Columns ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (keys.Count == 0)
            keys = [.. StockCountColumns.All];
        if (keys.FirstOrDefault(k => !StockCountColumns.All.Contains(k)) is { } unknown)
            return Result<FileDownload>.FailureKey("Export.UnknownColumn", HttpStatusCode.BadRequest, unknown);
        if (!currentUser.HasPermission(InventoryPermissions.StockViewCost))
            keys.Remove(StockCountColumns.DifferenceValue);

        var found = await counts.GetAsync(id, query.DifferencesOnly, cancellationToken);
        if (!found.IsSuccess)
            return Result<FileDownload>.FailureFrom(found);

        var count = found.Data!;
        if (count.Lines.Count > ExportLimits.MaxRows)
            return Result<FileDownload>.FailureKey("Export.TooManyRows");

        var title = localization.Resolve(query.DifferencesOnly ? "StockCount.DifferencesTitle" : "StockCount.Title");
        var table = new ExportTable(
            $"{title} · {count.Number}",
            query.DifferencesOnly ? DifferencesFileNamePrefix : FileNamePrefix,
            keys.Select(Column).ToList(),
            count.Lines.Select(line => (IReadOnlyList<object?>)keys.Select(k => Cell(line, k)).ToList()).ToList(),
            [
                new ExportFilter(localization.Resolve("StockCard.Filter.Warehouse"), count.WarehouseName),
                new ExportFilter(localization.Resolve("StockCount.Filter.Status"), localization.Resolve($"StockCount.Status.{count.Status}"))
            ]);
        return await export.ExportAsync(table, query.Format, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<FileDownload>> TemplateAsync(int id, CancellationToken cancellationToken = default)
    {
        var definition = await DefinitionAsync(id, cancellationToken);
        return definition.IsSuccess ? await import.TemplateAsync(definition.Data!, cancellationToken) : Result<FileDownload>.FailureFrom(definition);
    }

    /// <inheritdoc />
    public async Task<Result<ImportPreviewDto>> PreviewAsync(int id, AttachmentUpload file, CancellationToken cancellationToken = default)
    {
        var definition = await DefinitionAsync(id, cancellationToken);
        return definition.IsSuccess
            ? await import.PreviewAsync(definition.Data!, file, cancellationToken)
            : Result<ImportPreviewDto>.FailureFrom(definition);
    }

    /// <inheritdoc />
    public async Task<Result<ImportResultDto>> ImportAsync(int id, AttachmentUpload file, CancellationToken cancellationToken = default)
    {
        var definition = await DefinitionAsync(id, cancellationToken);
        return definition.IsSuccess
            ? await import.ImportAsync(definition.Data!, file, cancellationToken)
            : Result<ImportResultDto>.FailureFrom(definition);
    }

    /// <inheritdoc />
    public async Task<Result<FileDownload>> ErrorsFileAsync(int id, AttachmentUpload file, CancellationToken cancellationToken = default)
    {
        var definition = await DefinitionAsync(id, cancellationToken);
        return definition.IsSuccess
            ? await import.ErrorsFileAsync(definition.Data!, file, cancellationToken)
            : Result<FileDownload>.FailureFrom(definition);
    }

    /// <summary>The count's import, or why it takes none.</summary>
    private async Task<Result<StockCountImportDefinition>> DefinitionAsync(int id, CancellationToken cancellationToken)
    {
        var count = await context.StockCounts
            .Where(c => c.Id == id)
            .Select(c => new { c.Status, c.WarehouseId, c.Warehouse.NameAr, c.Warehouse.NameEn })
            .FirstOrDefaultAsync(cancellationToken);
        if (count is null)
            return Result<StockCountImportDefinition>.FailureKey("StockCount.NotFound", HttpStatusCode.NotFound);
        if (!await context.WarehouseKeepers.MayCountAsync(count.WarehouseId, currentUser, cancellationToken))
            return Result<StockCountImportDefinition>.FailureKey("StockCount.NotAllowed", HttpStatusCode.Forbidden,
                LocalizedNames.Pick(count.NameAr, count.NameEn, localization.CurrentLanguage));
        return count.Status switch
        {
            StockCountStatus.InProgress => Result<StockCountImportDefinition>.Success(new StockCountImportDefinition(context, counts, id)),
            _ => Result<StockCountImportDefinition>.FailureKey("StockCount.NotInProgress", HttpStatusCode.Conflict,
                localization.Resolve($"StockCount.Status.{count.Status}"))
        };
    }

    private string ColumnText(string key) => localization.Resolve(key is StockCountColumns.Code or StockCountColumns.Name
        ? $"Products.Column.{key}"
        : $"StockCount.Column.{key}");

    private ExportColumn Column(string key) => key switch
    {
        StockCountColumns.Book or StockCountColumns.Counted or StockCountColumns.Difference => new(ColumnText(key), ExportColumnKind.Quantity),
        StockCountColumns.DifferenceValue => new(ColumnText(key), ExportColumnKind.Money, Total: true),
        _ => new(ColumnText(key), ExportColumnKind.Text)
    };

    private static object? Cell(StockCountLineDto line, string key) => key switch
    {
        StockCountColumns.Code => line.Code,
        StockCountColumns.Name => line.Name,
        StockCountColumns.Book => line.BookQuantity,
        StockCountColumns.Counted => line.CountedQuantity,
        StockCountColumns.Difference => line.Difference,
        StockCountColumns.DifferenceValue => line.DifferenceValue,
        StockCountColumns.Note => line.Note,
        _ => null
    };
}
