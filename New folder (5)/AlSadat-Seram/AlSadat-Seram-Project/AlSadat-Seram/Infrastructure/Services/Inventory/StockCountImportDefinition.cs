using Application.Common;
using Application.Common.Import;
using Application.DTOs.Inventory;
using Application.Services.contract.Import;
using Application.Services.contract.Inventory;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Inventory;

/// <summary>
/// What was counted, from Excel (contract M4 §2.7). A row is refused when its product is unknown (D131),
/// repeats a code of the file, or is inactive and not on the sheet. Built per request by
/// <see cref="StockCountFileService"/>, which checks that the count is running first.
/// </summary>
public sealed class StockCountImportDefinition(AppDbContext context, IStockCountService counts, int countId)
    : IImportDefinition<StockCountImportRow>
{
    /// <inheritdoc />
    public string FileNamePrefix => "stock-count";

    /// <inheritdoc />
    public string TitleKey => "StockCount.Title";

    /// <inheritdoc />
    public IReadOnlyList<ImportField> Fields { get; } =
    [
        new(StockCountColumns.Code, "Products.Column.code", Required: true),
        new(StockCountColumns.Counted, "StockCount.Column.counted", Required: true),
        new(StockCountColumns.Note, "StockCount.Column.note", Required: false),
    ];

    /// <inheritdoc />
    public StockCountImportRow? Parse(ImportRowContext row)
    {
        var code = row.Text(StockCountColumns.Code, Products.CodeMaxLength);
        var counted = row.Decimal(StockCountColumns.Counted, 0, Quantities.Max);
        if (counted is { } value && !Quantities.HasValidScale(value))
            row.AddError(StockCountColumns.Counted, ImportErrorCodes.TooManyDecimals);
        var note = row.Text(StockCountColumns.Note, StockCountLine.NoteMaxLength);

        return row.IsValid && code is not null && counted is not null
            ? new StockCountImportRow(ProductCodes.Normalize(code), counted.Value, note)
            : null;
    }

    /// <inheritdoc />
    public async Task CheckAsync(IReadOnlyList<ImportCandidate<StockCountImportRow>> rows, CancellationToken cancellationToken)
    {
        var codes = rows.Select(r => r.Value.Code).Distinct().ToList();
        var products = await context.Products
            .AsNoTracking()
            .Where(p => codes.Contains(p.Code))
            .Select(p => new
            {
                p.Code,
                p.NameAr,
                p.IsActive,
                Line = context.StockCountLines
                    .Where(l => l.StockCountId == countId && l.ProductId == p.Id)
                    .Select(l => new { l.CountedQuantity })
                    .FirstOrDefault()
            })
            .ToDictionaryAsync(p => p.Code, cancellationToken);

        var first = new Dictionary<string, int>();
        foreach (var (row, value) in rows)
        {
            if (!products.TryGetValue(value.Code, out var product))
                row.AddError(StockCountColumns.Code, "Product.NotFound");
            else if (product.Line is null && !product.IsActive)
                row.AddError(StockCountColumns.Code, "Product.Inactive", product.NameAr);
            else if (!first.TryAdd(value.Code, row.Row))
                row.AddError(StockCountColumns.Code, ImportErrorCodes.DuplicateInFile, first[value.Code]);
            else if (product.Line is null)
                row.SetNote("StockCount.Import.NewLine");
            else if (product.Line.CountedQuantity is { } before && before != value.CountedQuantity)
                row.SetNote("StockCount.Import.WillChange", Quantities.Format(before), Quantities.Format(value.CountedQuantity));
        }
    }

    /// <inheritdoc />
    /// <remarks>Runs in the engine's transaction. The count was running a moment ago, so a refusal here is a race → 409 (D33).</remarks>
    public async Task SaveAsync(IReadOnlyList<StockCountImportRow> rows, CancellationToken cancellationToken)
    {
        var applied = await counts.ApplyImportAsync(countId, rows, cancellationToken);
        if (!applied.IsSuccess)
            throw new DbUpdateConcurrencyException($"The stock count closed during the import: {applied.MessageKey}.");
    }
}
