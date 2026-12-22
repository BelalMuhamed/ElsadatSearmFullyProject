using Application.Common;
using Application.DTOs.Files;
using Application.DTOs.Import;
using Application.DTOs.Inventory;
using Application.Services.contract.Finance;
using Application.Services.contract.Import;
using Application.Services.contract.Inventory;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Infrastructure.Services.Inventory;

/// <summary>Runs the import engine on <see cref="OpeningStockImportDefinition"/> for one warehouse (contract M4 §1.10).</summary>
public sealed class OpeningStockService(
    AppDbContext context,
    IImportService import,
    IStockLedger ledger,
    IJournalPostingService journal,
    ILocalizationService localization,
    TimeProvider timeProvider) : IOpeningStockService
{
    /// <inheritdoc />
    public async Task<Result<FileDownload>> TemplateAsync(int warehouseId, CancellationToken cancellationToken = default)
    {
        var definition = await DefinitionAsync(warehouseId, cancellationToken);
        return definition.IsSuccess ? await import.TemplateAsync(definition.Data!, cancellationToken) : Result<FileDownload>.FailureFrom(definition);
    }

    /// <inheritdoc />
    public async Task<Result<ImportPreviewDto>> PreviewAsync(int warehouseId, AttachmentUpload file, CancellationToken cancellationToken = default)
    {
        var definition = await DefinitionAsync(warehouseId, cancellationToken);
        return definition.IsSuccess
            ? await import.PreviewAsync(definition.Data!, file, cancellationToken)
            : Result<ImportPreviewDto>.FailureFrom(definition);
    }

    /// <inheritdoc />
    public async Task<Result<OpeningStockImportResultDto>> ImportAsync(int warehouseId, AttachmentUpload file, CancellationToken cancellationToken = default)
    {
        var definition = await DefinitionAsync(warehouseId, cancellationToken);
        if (!definition.IsSuccess)
            return Result<OpeningStockImportResultDto>.FailureFrom(definition);

        var result = await import.ImportAsync(definition.Data!, file, cancellationToken);
        return result.IsSuccess
            ? Result<OpeningStockImportResultDto>.SuccessKey("OpeningStock.Imported",
                new OpeningStockImportResultDto(result.Data!.Added, result.Data.Skipped, definition.Data!.JournalEntryNumber))
            : Result<OpeningStockImportResultDto>.FailureFrom(result);
    }

    /// <inheritdoc />
    public async Task<Result<FileDownload>> ErrorsFileAsync(int warehouseId, AttachmentUpload file, CancellationToken cancellationToken = default)
    {
        var definition = await DefinitionAsync(warehouseId, cancellationToken);
        return definition.IsSuccess
            ? await import.ErrorsFileAsync(definition.Data!, file, cancellationToken)
            : Result<FileDownload>.FailureFrom(definition);
    }

    /// <summary>The warehouse's import, or why it can't take opening stock.</summary>
    private async Task<Result<OpeningStockImportDefinition>> DefinitionAsync(int warehouseId, CancellationToken cancellationToken)
    {
        var warehouse = await context.Warehouses
            .AsNoTracking()
            .Where(w => w.Id == warehouseId)
            .Select(w => new { w.NameAr, w.NameEn, w.Status })
            .FirstOrDefaultAsync(cancellationToken);
        if (warehouse is null)
            return Result<OpeningStockImportDefinition>.FailureKey("Warehouse.NotFound", HttpStatusCode.NotFound);

        var name = LocalizedNames.Pick(warehouse.NameAr, warehouse.NameEn, localization.CurrentLanguage);
        var countNumber = await context.StockCounts.RunningNumberAsync(warehouseId, cancellationToken);
        if (WarehouseRefusals.Of(warehouse.Status, name, countNumber) is { } refusal)
            return Result<OpeningStockImportDefinition>.FailureKey(refusal.Key, HttpStatusCode.Conflict, refusal.Args);

        return Result<OpeningStockImportDefinition>.Success(
            new OpeningStockImportDefinition(context, ledger, journal, timeProvider, warehouseId, warehouse.NameAr));
    }
}
