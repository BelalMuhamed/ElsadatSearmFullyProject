using Application.Common;
using Application.Common.Import;
using Application.DTOs.Purchases;
using Application.Services.contract.Import;
using Domain.Entities;
using Domain.Entities.Purchases;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Purchases;

/// <summary>A purchase line read from the file.</summary>
public sealed record PurchaseLineImportRow(string Code, decimal Quantity, decimal UnitPrice, decimal? DiscountPercent);

/// <summary>
/// Purchase lines from Excel (contract M6 §2.6). It only reads: the valid rows go back to the form through
/// <see cref="Lines"/>. An unknown or inactive product is a row error (D131); a repeated one is allowed (D170).
/// Built per request by <see cref="PurchaseInvoiceService"/>.
/// </summary>
public sealed class PurchaseLineImportDefinition(AppDbContext context, string language) : IImportDefinition<PurchaseLineImportRow>
{
    /// <summary>Column keys.</summary>
    public const string CodeColumn = "code";
    public const string QuantityColumn = "quantity";
    public const string UnitPriceColumn = "unitPrice";
    public const string DiscountColumn = "discountPercent";

    private const decimal MaxPercent = 100m;

    /// <summary>The valid rows, in the file's order; filled by <see cref="CheckAsync"/>.</summary>
    public IReadOnlyList<ImportedPurchaseLineDto> Lines { get; private set; } = [];

    /// <inheritdoc />
    public string FileNamePrefix => "purchase-lines";

    /// <inheritdoc />
    public string TitleKey => "Purchases.Lines.Title";

    /// <inheritdoc />
    public IReadOnlyList<ImportField> Fields { get; } =
    [
        new(CodeColumn, "Products.Column.code", Required: true),
        new(QuantityColumn, "Purchases.Lines.quantity", Required: true),
        new(UnitPriceColumn, "Purchases.Lines.unitPrice", Required: true),
        new(DiscountColumn, "Purchases.Lines.discountPercent", Required: false),
    ];

    /// <inheritdoc />
    public PurchaseLineImportRow? Parse(ImportRowContext row)
    {
        var code = row.Text(CodeColumn, Products.CodeMaxLength);
        var quantity = row.Decimal(QuantityColumn, 0, Quantities.Max);
        if (quantity is { } typed && !Quantities.IsValidLine(typed))
            row.AddError(QuantityColumn, PurchaseDraftRules.InvalidQuantity);
        var price = Money(row, UnitPriceColumn, PurchaseTotals.MaxUnitPrice);
        var discount = Money(row, DiscountColumn, MaxPercent);

        return row.IsValid && code is not null && quantity is not null && price is not null
            ? new PurchaseLineImportRow(ProductCodes.Normalize(code), quantity.Value, price.Value, discount is 0m ? null : discount)
            : null;
    }

    /// <inheritdoc />
    public async Task CheckAsync(IReadOnlyList<ImportCandidate<PurchaseLineImportRow>> rows, CancellationToken cancellationToken)
    {
        // A file over the limit is refused by the caller, so its products aren't read.
        if (rows.Count > PurchaseInvoice.MaxLines)
            return;

        var codes = rows.Select(r => r.Value.Code).Distinct().ToList();
        var products = await context.Products
            .AsNoTracking()
            .Where(p => codes.Contains(p.Code))
            .Select(p => new { p.Id, p.Code, p.NameAr, p.NameEn, p.IsActive })
            .ToDictionaryAsync(p => p.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var lines = new List<ImportedPurchaseLineDto>();
        foreach (var (row, value) in rows)
        {
            if (!products.TryGetValue(value.Code, out var product))
                row.AddError(CodeColumn, "Product.NotFound");
            else if (!product.IsActive)
                row.AddError(CodeColumn, "Product.Inactive", product.NameAr);
            else
                lines.Add(new ImportedPurchaseLineDto(product.Id, product.Code,
                    LocalizedNames.Pick(product.NameAr, product.NameEn, language), value.Quantity, value.UnitPrice, value.DiscountPercent));
        }
        Lines = lines;
    }

    /// <inheritdoc />
    /// <remarks>Never called: the form saves the lines with the draft.</remarks>
    public Task SaveAsync(IReadOnlyList<PurchaseLineImportRow> rows, CancellationToken cancellationToken)
        => throw new NotSupportedException("Purchase lines are saved with their draft, never by the import.");

    private static decimal? Money(ImportRowContext row, string column, decimal max)
    {
        var value = row.Decimal(column, 0, max);
        if (value is { } typed && decimal.Round(typed, PurchaseTotals.MoneyDecimals) != typed)
            row.AddError(column, ImportErrorCodes.TooManyMoneyDecimals);
        return value;
    }
}
