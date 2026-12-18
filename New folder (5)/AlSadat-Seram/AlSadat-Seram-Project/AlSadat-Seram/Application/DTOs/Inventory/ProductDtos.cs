using Application.CommonPagination;
using Application.DTOs.Export;
using Domain.Common;
using Domain.Entities;
using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Inventory;

/// <summary>The products list filters (contract M4 §2.1); all optional, all in the URL (D58).</summary>
public class ProductListQuery : PageRequest
{
    /// <summary>Longest search text.</summary>
    public const int SearchMaxLength = 100;

    /// <summary>Part of the Arabic or English name, or the start of the code.</summary>
    [StringLength(SearchMaxLength, ErrorMessage = "Common.TooLong")]
    public string? Search { get; set; }

    /// <summary>Only this category.</summary>
    public int? CategoryId { get; set; }

    /// <summary>Only active (true) or inactive (false) products.</summary>
    public bool? IsActive { get; set; }
}

/// <summary>A row of the products list (screen 31).</summary>
public sealed record ProductListItemDto(
    int Id,
    string Code,
    string Name,
    string CategoryName,
    decimal SellingPrice,
    int PointsPerUnit,
    decimal TotalQuantity,
    bool IsActive,
    bool HasImage);

/// <summary>A warehouse card on the product file (screen 32).</summary>
/// <param name="WarehouseId">The warehouse.</param>
/// <param name="Name">Its name in the request's language.</param>
/// <param name="Quantity">The quantity there.</param>
/// <param name="Status">Its level against the product's minimum (<c>Out</c>, <c>Critical</c>, <c>Near</c>, <c>Safe</c>).</param>
/// <param name="AvgCost">Average unit cost; null without <c>Inventory.Stock.ViewCost</c>.</param>
/// <param name="Value">Quantity × average cost; null without <c>Inventory.Stock.ViewCost</c>.</param>
/// <param name="OutSince">The day the last movement emptied it; null until stock movements exist (M4-S3).</param>
public sealed record ProductWarehouseDto(
    int WarehouseId, string Name, decimal Quantity, string Status, decimal? AvgCost, decimal? Value, DateOnly? OutSince);

/// <summary>The head of the product file and its warehouse cards (contract M4 §2.1).</summary>
/// <param name="CodeLocked">True once the product has moved: the code can't change any more.</param>
public sealed record ProductDetailsDto(
    int Id,
    string Code,
    string Name,
    string NameAr,
    string? NameEn,
    int CategoryId,
    string CategoryName,
    decimal SellingPrice,
    int PointsPerUnit,
    decimal MinStockPerWarehouse,
    bool IsActive,
    bool HasImage,
    bool CodeLocked,
    IReadOnlyList<ProductWarehouseDto> Warehouses);

/// <summary>Add or edit a product (contract M4 §2.1). The image is uploaded on its own.</summary>
public sealed class SaveProductRequest
{
    /// <summary>Highest selling price accepted.</summary>
    public const double MaxPrice = 999_999_999;

    /// <summary>Highest minimum stock accepted.</summary>
    public const double MaxMinStock = 999_999_999;

    [Required(ErrorMessage = "Common.Required")]
    [MaxLength(ILocalizedName.MaxLength, ErrorMessage = "Common.TooLong")]
    public string NameAr { get; set; } = string.Empty;

    [MaxLength(ILocalizedName.MaxLength, ErrorMessage = "Common.TooLong")]
    public string? NameEn { get; set; }

    /// <summary>Letters, digits and «-»; stored upper-case.</summary>
    [Required(ErrorMessage = "Common.Required")]
    [MaxLength(Products.CodeMaxLength, ErrorMessage = "Common.TooLong")]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "Common.Required")]
    public int? CategoryId { get; set; }

    [Required(ErrorMessage = "Common.Required")]
    [Range(0, MaxPrice, ErrorMessage = "Common.NotNegative")]
    public decimal? SellingPrice { get; set; }

    [Required(ErrorMessage = "Common.Required")]
    [Range(0, int.MaxValue, ErrorMessage = "Common.NotNegative")]
    public int? PointsPerUnit { get; set; }

    /// <summary>0 = no minimum.</summary>
    [Range(0, MaxMinStock, ErrorMessage = "Common.NotNegative")]
    public decimal MinStockPerWarehouse { get; set; }
}

/// <summary>The products as Excel or PDF (D59): the list filters, the columns, and the picked ids or one page.</summary>
public sealed class ProductExportQuery
{
    [StringLength(ProductListQuery.SearchMaxLength, ErrorMessage = "Common.TooLong")]
    public string? Search { get; set; }

    public int? CategoryId { get; set; }

    public bool? IsActive { get; set; }

    public ExportFormat Format { get; set; } = ExportFormat.Excel;

    /// <summary>Column keys separated by commas (<see cref="ProductExportColumns"/>); empty = all.</summary>
    public string? Columns { get; set; }

    /// <summary>Picked product ids separated by commas.</summary>
    public string? Ids { get; set; }

    /// <summary>With <see cref="PageSize"/>: that page of the list only.</summary>
    public int? Page { get; set; }

    public int? PageSize { get; set; }
}

/// <summary>The keys of the products export columns (contract M4 §2.1).</summary>
public static class ProductExportColumns
{
    public const string Code = "code";
    public const string Name = "name";
    public const string NameEn = "nameEn";
    public const string Category = "category";
    public const string SellingPrice = "sellingPrice";
    public const string PointsPerUnit = "pointsPerUnit";
    public const string MinStockPerWarehouse = "minStockPerWarehouse";
    public const string TotalQuantity = "totalQuantity";
    public const string IsActive = "isActive";

    /// <summary>Every column, in the table's order.</summary>
    public static readonly IReadOnlyList<string> All =
        [Code, Name, NameEn, Category, SellingPrice, PointsPerUnit, MinStockPerWarehouse, TotalQuantity, IsActive];
}
