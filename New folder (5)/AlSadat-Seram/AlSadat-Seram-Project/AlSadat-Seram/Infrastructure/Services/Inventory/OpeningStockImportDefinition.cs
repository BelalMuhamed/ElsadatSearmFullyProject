using Application.Common;
using Application.Common.Import;
using Application.DTOs.FinanceDtos.Posting;
using Application.DTOs.Inventory;
using Application.Services.contract.Finance;
using Application.Services.contract.Import;
using Application.Services.contract.Inventory;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Printing;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Inventory;

/// <summary>One opening-stock row.</summary>
/// <param name="Code">The product code as stored (trimmed, upper-case).</param>
/// <param name="Quantity">Quantity, above zero.</param>
/// <param name="UnitCost">Unit cost, zero or more.</param>
public sealed record OpeningStockRow(string Code, decimal Quantity, decimal UnitCost);

/// <summary>
/// Opening stock of one warehouse (contract M4 §1.10, D125). A row is refused when its product is
/// unknown (D131) or inactive, already has a movement in this warehouse, or repeats a code of the file.
/// Built per request by <see cref="OpeningStockService"/>, which checks the warehouse first.
/// </summary>
public sealed class OpeningStockImportDefinition(
    AppDbContext context,
    IStockLedger ledger,
    IJournalPostingService journal,
    TimeProvider timeProvider,
    int warehouseId,
    string warehouseName) : IImportDefinition<OpeningStockRow>
{
    /// <summary>Column keys.</summary>
    public const string CodeColumn = "code";
    public const string QuantityColumn = "quantity";
    public const string UnitCostColumn = "unitCost";

    /// <summary>The largest quantity or unit cost a row may carry.</summary>
    public const decimal MaxValue = 999_999_999m;

    /// <summary>The smallest quantity: one thousandth (D124).</summary>
    public const decimal MinQuantity = 0.001m;

    /// <summary>The entry's statement; data, written in the company's language like other system entries.</summary>
    private const string EntryDescriptionFormat = "رصيد افتتاحي · {0}";

    /// <summary>The movements' document number when every row cost zero, so no entry was posted.</summary>
    public const string NoEntryNumber = "—";

    /// <inheritdoc />
    public string FileNamePrefix => "opening-stock";

    /// <inheritdoc />
    public string TitleKey => "OpeningStock.Title";

    /// <inheritdoc />
    public IReadOnlyList<ImportField> Fields { get; } =
    [
        new(CodeColumn, "Products.Column.code", Required: true),
        new(QuantityColumn, "OpeningStock.Column.quantity", Required: true),
        new(UnitCostColumn, "OpeningStock.Column.unitCost", Required: true),
    ];

    /// <summary>The posted entry's number after <see cref="SaveAsync"/>; null when nothing cost anything.</summary>
    public string? JournalEntryNumber { get; private set; }

    /// <inheritdoc />
    public OpeningStockRow? Parse(ImportRowContext row)
    {
        var code = row.Text(CodeColumn, Products.CodeMaxLength);
        var quantity = row.Decimal(QuantityColumn, MinQuantity, MaxValue);
        if (quantity is { } value && !Quantities.HasValidScale(value))
            row.AddError(QuantityColumn, ImportErrorCodes.TooManyDecimals);
        var unitCost = row.Decimal(UnitCostColumn, 0, MaxValue);

        return row.IsValid && code is not null && quantity is not null && unitCost is not null
            ? new OpeningStockRow(ProductCodes.Normalize(code), quantity.Value, unitCost.Value)
            : null;
    }

    /// <inheritdoc />
    public async Task CheckAsync(IReadOnlyList<ImportCandidate<OpeningStockRow>> rows, CancellationToken cancellationToken)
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
                HasMoved = context.StockMovements.Any(m => m.ProductId == p.Id && m.WarehouseId == warehouseId)
            })
            .ToDictionaryAsync(p => p.Code, cancellationToken);

        var first = new Dictionary<string, int>();
        foreach (var (row, value) in rows)
        {
            if (!products.TryGetValue(value.Code, out var product))
                row.AddError(CodeColumn, "Product.NotFound");
            else if (!product.IsActive)
                row.AddError(CodeColumn, "Product.Inactive", product.NameAr);
            else if (product.HasMoved)
                row.AddError(CodeColumn, "OpeningStock.HasMovements");
            else if (!first.TryAdd(value.Code, row.Row))
                row.AddError(CodeColumn, ImportErrorCodes.DuplicateInFile, first[value.Code]);
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// Runs inside the engine's transaction: the entry first (its number goes on the movements), then
    /// the movements. The service checked the warehouse, so a refusal here is a race and rolls back (D24).
    /// </remarks>
    public async Task SaveAsync(IReadOnlyList<OpeningStockRow> rows, CancellationToken cancellationToken)
    {
        var codes = rows.Select(r => r.Code).ToList();
        var productIds = await context.Products
            .Where(p => codes.Contains(p.Code))
            .ToDictionaryAsync(p => p.Code, p => p.Id, cancellationToken);

        var total = decimal.Round(rows.Sum(r => r.Quantity * r.UnitCost), JournalDraftRules.AmountDecimals);
        if (total > 0)
        {
            var draft = new JournalDraft(
                CompanyClock.Now(timeProvider).Date,
                string.Format(EntryDescriptionFormat, warehouseName),
                JournalSourceType.OpeningStock,
                warehouseId,
                [JournalDraftLine.DebitTo(SystemAccountCode.Inventory, total), JournalDraftLine.CreditTo(SystemAccountCode.OpeningBalances, total)]);
            var posted = await journal.PostAsync(draft, cancellationToken);
            if (!posted.IsSuccess)
                throw new InvalidOperationException($"The opening-stock entry was refused: {posted.MessageKey}.");
            JournalEntryNumber = posted.Data!.EntryNumber;
        }

        var moved = await ledger.ApplyAsync(new StockMovementBatch(
            SourceType: null,
            SourceId: null,
            JournalEntryNumber ?? NoEntryNumber,
            [.. rows.Select(r => new StockMovementLine(productIds[r.Code], warehouseId, StockMovementType.OpeningBalance, r.Quantity, r.UnitCost))]),
            cancellationToken);
        if (!moved.IsSuccess)
            throw new InvalidOperationException($"The opening stock was refused: {moved.MessageKey}.");
    }
}
