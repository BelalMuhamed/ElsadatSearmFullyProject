using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Inventory;

/// <summary>Which products a form may pick (contract M4 §2.8).</summary>
public enum ProductLookupPurpose
{
    /// <summary>Sales and inspections: active products, with the quantity in <c>warehouseId</c> when given.</summary>
    Sale = 1,

    /// <summary>Purchases: active products.</summary>
    Purchase = 2,

    /// <summary>Transfers: products with a quantity above zero in <c>warehouseId</c> (required).</summary>
    Transfer = 3,

    /// <summary>Filters and counts: every product, the inactive ones too.</summary>
    Any = 4
}

/// <summary>Which warehouses a form may pick (contract M4 §2.8).</summary>
public enum WarehouseLookupPurpose
{
    /// <summary>Documents that move stock: active warehouses only.</summary>
    Movement = 1,

    /// <summary>Filters: every warehouse, the inactive ones too.</summary>
    Any = 2
}

/// <summary>Which users a form may pick (contract M4 §2.8).</summary>
public enum UserLookupPurpose
{
    /// <summary>A warehouse keeper: active users who are not customers or plumbers.</summary>
    Keeper = 1
}

/// <summary>The products picker's query.</summary>
public sealed class ProductLookupQuery
{
    /// <summary>The most products one answer holds.</summary>
    public const int MaxItems = 50;

    public ProductLookupPurpose Purpose { get; set; } = ProductLookupPurpose.Any;

    /// <summary>Part of the Arabic or English name, or the start of the code.</summary>
    [StringLength(ProductListQuery.SearchMaxLength, ErrorMessage = "Common.TooLong")]
    public string? Search { get; set; }

    /// <summary>The warehouse whose quantities are shown; required for <see cref="ProductLookupPurpose.Transfer"/>.</summary>
    public int? WarehouseId { get; set; }

    /// <summary>The product the form already holds, listed even if it no longer fits.</summary>
    public int? IncludeId { get; set; }
}

/// <summary>A product in a picker.</summary>
/// <param name="Available">The quantity in the asked warehouse; null when no warehouse was given.</param>
public sealed record ProductLookupDto(
    int Id, string Code, string Name, decimal SellingPrice, int PointsPerUnit, bool IsActive, decimal? Available);

/// <summary>A warehouse in a picker.</summary>
/// <param name="IsMine">The signed-in user keeps it.</param>
/// <param name="Status"><c>Active</c>, <c>Counting</c> or <c>Inactive</c>.</param>
public sealed record WarehouseLookupDto(int Id, string Name, bool IsDefault, bool IsMine, string Status);

/// <summary>The users picker's query.</summary>
public sealed class UserLookupQuery
{
    /// <summary>Longest user id (<c>AspNetUsers.Id</c>).</summary>
    private const int UserIdMaxLength = 450;

    /// <summary>The most users one answer holds.</summary>
    public const int MaxItems = 50;

    public UserLookupPurpose Purpose { get; set; } = UserLookupPurpose.Keeper;

    /// <summary>Part of the full name.</summary>
    [StringLength(ProductListQuery.SearchMaxLength, ErrorMessage = "Common.TooLong")]
    public string? Search { get; set; }

    /// <summary>The user the form already holds, listed even if they no longer fit.</summary>
    [StringLength(UserIdMaxLength, ErrorMessage = "Common.TooLong")]
    public string? IncludeId { get; set; }
}

/// <summary>A user in a picker, with their permission category.</summary>
public sealed record UserLookupDto(string Id, string Name, string? CategoryName);
