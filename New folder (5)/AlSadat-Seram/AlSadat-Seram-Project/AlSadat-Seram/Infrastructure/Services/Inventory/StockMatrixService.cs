using Application.Common;
using Application.CommonPagination;
using Application.DTOs.Export;
using Application.DTOs.Files;
using Application.DTOs.Inventory;
using Application.Services.contract.Export;
using Application.Services.contract.Inventory;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Printing;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Infrastructure.Services.Inventory;

/// <inheritdoc cref="IStockMatrixService" />
public sealed class StockMatrixService(
    AppDbContext context,
    IExportService export,
    ILocalizationService localization) : IStockMatrixService
{
    private const string FileNamePrefix = "stock-matrix";
    private const string ArabicListSeparator = "، ";
    private const string ListSeparator = ", ";

    /// <inheritdoc />
    public async Task<Result<StockMatrixDto>> GetAsync(StockMatrixQuery query, CancellationToken cancellationToken = default)
    {
        var columns = await ColumnsAsync(query.WarehouseId, cancellationToken);
        if (!columns.IsSuccess)
            return Result<StockMatrixDto>.FailureFrom(columns);

        var warehouses = columns.Data!;
        var products = Filtered(query, warehouses);
        var count = await products.CountAsync(cancellationToken);
        var attention = await Attention(warehouses).CountAsync(s => products.Any(p => p.Id == s.ProductId), cancellationToken);
        var rows = await RowsAsync(products, warehouses, (query.Page - 1) * query.PageSize, query.PageSize, cancellationToken);
        return Result<StockMatrixDto>.Success(new StockMatrixDto(
            warehouses,
            new StockMatrixSummaryDto(count, warehouses.Count, attention),
            new PagedResult<StockMatrixRowDto>(rows, count, query.Page, query.PageSize)));
    }

    /// <inheritdoc />
    public async Task<Result<FileDownload>> ExportAsync(StockMatrixExportQuery query, CancellationToken cancellationToken = default)
    {
        var columns = await ColumnsAsync(query.WarehouseId, cancellationToken);
        if (!columns.IsSuccess)
            return Result<FileDownload>.FailureFrom(columns);

        var warehouses = columns.Data!;
        var rows = await RowsAsync(Filtered(query, warehouses), warehouses, 0, ExportLimits.MaxRows + 1, cancellationToken);
        if (rows.Count > ExportLimits.MaxRows)
            return Result<FileDownload>.FailureKey("Export.TooManyRows");

        var table = new ExportTable(
            localization.Resolve("Stock.Matrix.Title"),
            FileNamePrefix,
            [
                new ExportColumn(localization.Resolve("Products.Column.code"), ExportColumnKind.Text),
                new ExportColumn(localization.Resolve("Products.Column.name"), ExportColumnKind.Text),
                .. warehouses.Select(w => new ExportColumn(w.Name, ExportColumnKind.Quantity)),
                new ExportColumn(localization.Resolve("Stock.Matrix.Column.total"), ExportColumnKind.Quantity),
                new ExportColumn(localization.Resolve("Products.Column.minStockPerWarehouse"), ExportColumnKind.Quantity),
                new ExportColumn(localization.Resolve("Stock.Matrix.Column.status"), ExportColumnKind.Text)
            ],
            [.. rows.Select(r => (IReadOnlyList<object?>)
                [r.Code, r.Name, .. r.Cells.Select(c => (object?)c.Quantity), r.Total.Quantity, r.MinStockPerWarehouse, StatusText(r.Total)])],
            await FiltersAsync(query, warehouses, cancellationToken));
        return await export.ExportAsync(table, query.Format, cancellationToken);
    }

    /// <summary>The shown warehouses: working or being counted, the default first; or the chosen one only.</summary>
    private async Task<Result<List<StockMatrixWarehouseDto>>> ColumnsAsync(int? warehouseId, CancellationToken cancellationToken)
    {
        var language = localization.CurrentLanguage;
        var warehouses = await context.Warehouses
            .AsNoTracking()
            .Where(w => warehouseId == null ? w.Status != WarehouseStatus.Inactive : w.Id == warehouseId)
            .OrderByDescending(w => w.IsDefault)
            .ThenBy(LocalizedNames.Selector<Warehouse>(language))
            .Select(w => new { w.Id, w.NameAr, w.NameEn, w.Status })
            .ToListAsync(cancellationToken);
        if (warehouseId is not null)
        {
            if (warehouses.Count == 0)
                return Result<List<StockMatrixWarehouseDto>>.FailureKey("Warehouse.NotFound", HttpStatusCode.NotFound);
            if (warehouses[0].Status == WarehouseStatus.Inactive)
                return Result<List<StockMatrixWarehouseDto>>.FailureKey("Warehouse.Inactive", HttpStatusCode.Conflict,
                    LocalizedNames.Pick(warehouses[0].NameAr, warehouses[0].NameEn, language));
        }

        return Result<List<StockMatrixWarehouseDto>>.Success(
            [.. warehouses.Select(w => new StockMatrixWarehouseDto(w.Id, LocalizedNames.Pick(w.NameAr, w.NameEn, language)))]);
    }

    private IQueryable<Products> Filtered(IStockMatrixFilters filters, List<StockMatrixWarehouseDto> warehouses)
    {
        var warehouseIds = warehouses.Select(w => w.Id).ToList();
        var products = context.Products.AsNoTracking()
            .Matching(filters.Search, filters.CategoryId)
            .Where(p => p.IsActive || context.Stocks.Any(s => s.ProductId == p.Id && warehouseIds.Contains(s.WarehouseId) && s.Quantity > 0));
        if (!filters.BelowMin)
            return products;

        var attention = Attention(warehouses);
        return products.Where(p => attention.Any(s => s.ProductId == p.Id));
    }

    /// <summary><see cref="StockMatrixRules.NeedsAttention"/> in SQL: out, or below the product's minimum.</summary>
    private IQueryable<Stock> Attention(List<StockMatrixWarehouseDto> warehouses)
    {
        var warehouseIds = warehouses.Select(w => w.Id).ToList();
        return context.Stocks.AsNoTracking().Where(s => warehouseIds.Contains(s.WarehouseId)
            && (s.Quantity <= 0 || context.Products.Any(p => p.Id == s.ProductId && s.Quantity < p.MinStockPerWarehouse)));
    }

    /// <summary>A slice of the products by name, with their cells.</summary>
    private async Task<List<StockMatrixRowDto>> RowsAsync(
        IQueryable<Products> products, List<StockMatrixWarehouseDto> warehouses, int skip, int take, CancellationToken cancellationToken)
    {
        var language = localization.CurrentLanguage;
        var page = products.OrderBy(LocalizedNames.Selector<Products>(language)).ThenBy(p => p.Id).Skip(skip).Take(take);
        var rows = await page
            .Select(p => new { p.Id, p.NameAr, p.NameEn, p.Code, p.MinStockPerWarehouse })
            .ToListAsync(cancellationToken);

        var productIds = rows.Select(p => p.Id).ToList();
        var warehouseIds = warehouses.Select(w => w.Id).ToList();
        var stocks = await context.Stocks
            .AsNoTracking()
            .Where(s => productIds.Contains(s.ProductId) && warehouseIds.Contains(s.WarehouseId))
            .Select(s => new { s.ProductId, s.WarehouseId, s.Quantity })
            .ToDictionaryAsync(s => (s.ProductId, s.WarehouseId), s => s.Quantity, cancellationToken);

        return rows.Select(p =>
        {
            var quantities = warehouses
                .Select(w => stocks.TryGetValue((p.Id, w.Id), out var quantity) ? quantity : (decimal?)null)
                .ToList();
            var levels = quantities.ConvertAll(q => StockLevels.Of(q, p.MinStockPerWarehouse));
            var total = StockMatrixRules.Total(quantities, p.MinStockPerWarehouse);
            return new StockMatrixRowDto(
                p.Id, LocalizedNames.Pick(p.NameAr, p.NameEn, language), p.Code, p.MinStockPerWarehouse,
                [.. warehouses.Select((w, i) => new StockMatrixCellDto(w.Id, quantities[i], levels[i].ToString()))],
                new StockMatrixTotalDto(
                    total.Quantity, total.MinTotal, total.Level.ToString(), total.Hint?.ToString(),
                    total.Hint == StockHint.Misdistributed
                        ? [.. warehouses.Where((_, i) => StockMatrixRules.NeedsAttention(levels[i])).Select(w => w.Name)]
                        : []));
        }).ToList();
    }

    /// <summary>«قرّب من الحد · طنطا محتاجة تحويل».</summary>
    private string StatusText(StockMatrixTotalDto total)
    {
        var status = localization.Resolve($"Stock.Status.{total.Status}");
        if (total.Hint is null)
            return status;

        var separator = LocalizedNames.IsEnglish(localization.CurrentLanguage) ? ListSeparator : ArabicListSeparator;
        return $"{status} · {localization.Resolve($"Stock.Hint.{total.Hint}", string.Join(separator, total.HintWarehouses))}";
    }

    private async Task<IReadOnlyList<ExportFilter>> FiltersAsync(
        IStockMatrixFilters filters, List<StockMatrixWarehouseDto> warehouses, CancellationToken cancellationToken)
    {
        var list = new List<ExportFilter>();
        if (filters.Search?.Trim() is { Length: > 0 } search)
            list.Add(new ExportFilter(localization.Resolve("Products.Filter.Search"), search));
        if (filters.CategoryId is { } categoryId)
        {
            var name = await context.ProductCategories
                .Where(c => c.Id == categoryId)
                .Select(c => new { c.NameAr, c.NameEn })
                .FirstOrDefaultAsync(cancellationToken);
            if (name is not null)
                list.Add(new ExportFilter(localization.Resolve("Products.Column.category"),
                    LocalizedNames.Pick(name.NameAr, name.NameEn, localization.CurrentLanguage)));
        }
        if (filters.WarehouseId is not null)
            list.Add(new ExportFilter(localization.Resolve("StockCard.Filter.Warehouse"), warehouses[0].Name));
        if (filters.BelowMin)
            list.Add(new ExportFilter(localization.Resolve("Stock.Matrix.Column.status"), localization.Resolve("Stock.Matrix.Filter.BelowMin")));
        return list;
    }
}
