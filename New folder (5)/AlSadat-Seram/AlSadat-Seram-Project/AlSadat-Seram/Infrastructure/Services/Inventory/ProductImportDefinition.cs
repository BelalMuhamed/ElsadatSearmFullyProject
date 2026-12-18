using Application.Common;
using Application.Common.Import;
using Application.DTOs.Inventory;
using Application.Services.contract.Import;
using Domain.Common;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Inventory;

/// <summary>A product read from the file.</summary>
/// <param name="Code">The code as stored (trimmed, upper-case).</param>
/// <param name="NameAr">Arabic name.</param>
/// <param name="NameEn">English name, if any.</param>
/// <param name="Category">The category's name as written.</param>
/// <param name="SellingPrice">Selling price.</param>
/// <param name="PointsPerUnit">Loyalty points per unit.</param>
/// <param name="MinStockPerWarehouse">The minimum per warehouse; 0 when the cell is empty.</param>
public sealed record ImportedProduct(
    string Code, string NameAr, string? NameEn, string Category, decimal SellingPrice, int PointsPerUnit, decimal MinStockPerWarehouse);

/// <summary>
/// Importing products (contract M4 §2.1). It only adds products, and it never adds a category: an
/// unknown one is a row error, and an inactive one too, so the category is added on its tab first (D131).
/// </summary>
public sealed class ProductImportDefinition(AppDbContext context) : IImportDefinition<ImportedProduct>
{
    /// <summary>Column keys.</summary>
    public const string CodeColumn = "code";
    public const string NameArColumn = "nameAr";
    public const string NameEnColumn = "nameEn";
    public const string CategoryColumn = "category";
    public const string SellingPriceColumn = "sellingPrice";
    public const string PointsColumn = "pointsPerUnit";
    public const string MinStockColumn = "minStockPerWarehouse";

    /// <inheritdoc />
    public string FileNamePrefix => "products";

    /// <inheritdoc />
    public string TitleKey => "Products.Title";

    /// <inheritdoc />
    public IReadOnlyList<ImportField> Fields { get; } =
    [
        new(CodeColumn, "Products.Column.code", Required: true),
        new(NameArColumn, "Products.Import.NameAr", Required: true),
        new(NameEnColumn, "Products.Import.NameEn", Required: false),
        new(CategoryColumn, "Products.Column.category", Required: true),
        new(SellingPriceColumn, "Products.Column.sellingPrice", Required: true),
        new(PointsColumn, "Products.Column.pointsPerUnit", Required: true),
        new(MinStockColumn, "Products.Column.minStockPerWarehouse", Required: false),
    ];

    /// <inheritdoc />
    public ImportedProduct? Parse(ImportRowContext row)
    {
        var code = row.Text(CodeColumn, Products.CodeMaxLength);
        if (code is not null && !ProductCodes.IsValid(code))
            row.AddError(CodeColumn, "Product.InvalidCode");
        var nameAr = row.Text(NameArColumn, ILocalizedName.MaxLength);
        var nameEn = row.Text(NameEnColumn, ILocalizedName.MaxLength);
        var category = row.Text(CategoryColumn, ILocalizedName.MaxLength);
        var price = row.Decimal(SellingPriceColumn, 0, (decimal)SaveProductRequest.MaxPrice);
        var points = row.Integer(PointsColumn, 0, int.MaxValue);
        var minStock = row.Decimal(MinStockColumn, 0, (decimal)SaveProductRequest.MaxMinStock);

        return row.IsValid && code is not null && nameAr is not null && category is not null && price is not null && points is not null
            ? new ImportedProduct(ProductCodes.Normalize(code), nameAr, nameEn, category, price.Value, points.Value, minStock ?? 0)
            : null;
    }

    /// <inheritdoc />
    public async Task CheckAsync(IReadOnlyList<ImportCandidate<ImportedProduct>> rows, CancellationToken cancellationToken)
    {
        var categories = await CategoriesAsync(cancellationToken);
        var existing = await context.Products
            .AsNoTracking()
            .Select(p => new { p.Code, p.NameAr })
            .ToListAsync(cancellationToken);
        var codes = existing.Select(p => Key(p.Code)).ToHashSet();
        var names = existing.Select(p => Key(p.NameAr)).ToHashSet();

        var firstCode = new Dictionary<string, int>();
        var firstName = new Dictionary<string, int>();
        foreach (var (row, product) in rows)
        {
            if (codes.Contains(Key(product.Code)))
                row.AddError(CodeColumn, "Product.CodeTaken");
            else if (!firstCode.TryAdd(Key(product.Code), row.Row))
                row.AddError(CodeColumn, ImportErrorCodes.DuplicateInFile, firstCode[Key(product.Code)]);

            if (names.Contains(Key(product.NameAr)))
                row.AddError(NameArColumn, "Product.NameTaken");
            else if (!firstName.TryAdd(Key(product.NameAr), row.Row))
                row.AddError(NameArColumn, ImportErrorCodes.DuplicateInFile, firstName[Key(product.NameAr)]);

            if (!categories.TryGetValue(Key(product.Category), out var category))
                row.AddError(CategoryColumn, "Products.Import.UnknownCategory", product.Category);
            else if (!category.IsActive)
                row.AddError(CategoryColumn, "ProductCategory.Inactive");
        }
    }

    /// <inheritdoc />
    public async Task SaveAsync(IReadOnlyList<ImportedProduct> rows, CancellationToken cancellationToken)
    {
        var categories = await CategoriesAsync(cancellationToken);
        foreach (var row in rows)
        {
            var product = new Products
            {
                Code = row.Code,
                CategoryId = categories[Key(row.Category)].Id,
                SellingPrice = row.SellingPrice,
                PointsPerUnit = row.PointsPerUnit,
                MinStockPerWarehouse = row.MinStockPerWarehouse
            };
            LocalizedNames.Apply(product, row.NameAr, row.NameEn);
            context.Products.Add(product);
        }
        await context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>The categories by their Arabic and their English name.</summary>
    private async Task<Dictionary<string, (int Id, bool IsActive)>> CategoriesAsync(CancellationToken cancellationToken)
    {
        var rows = await context.ProductCategories
            .AsNoTracking()
            .Select(c => new { c.Id, c.NameAr, c.NameEn, c.IsActive })
            .ToListAsync(cancellationToken);

        var byName = new Dictionary<string, (int Id, bool IsActive)>();
        foreach (var row in rows)
            byName[Key(row.NameAr)] = (row.Id, row.IsActive);
        // An English name never hides another category's Arabic one.
        foreach (var row in rows.Where(r => r.NameEn is not null))
            byName.TryAdd(Key(row.NameEn!), (row.Id, row.IsActive));
        return byName;
    }

    private static string Key(string name) => name.Trim().ToUpperInvariant();
}
