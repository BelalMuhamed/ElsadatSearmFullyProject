using Application.DTOs.Settings;
using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Inventory;

/// <summary>The warehouses list filter (contract M4 §2.3).</summary>
public sealed class WarehouseListQuery
{
    /// <summary>Also the inactive warehouses («الموقوفة»).</summary>
    public bool IncludeInactive { get; set; }
}

/// <summary>A warehouse's keeper.</summary>
public sealed record WarehouseKeeperDto(string Id, string Name);

/// <summary>A warehouse card on screen 35.</summary>
/// <param name="Id">The warehouse.</param>
/// <param name="Name">Its name in the request's language.</param>
/// <param name="NameAr">Arabic name, for the edit form.</param>
/// <param name="NameEn">English name, for the edit form.</param>
/// <param name="IsDefault">The default warehouse.</param>
/// <param name="Status"><c>Active</c>, <c>Counting</c> or <c>Inactive</c>.</param>
/// <param name="Keeper">The keeper; null = none.</param>
/// <param name="ProductCount">Products with a quantity above zero.</param>
/// <param name="TotalValue">Stock value at cost; null without <c>Inventory.Stock.ViewCost</c>.</param>
/// <param name="RunningCountId">The count that freezes it; null = none.</param>
/// <param name="CanDeactivate">Active and not the default.</param>
/// <param name="DeactivateBlockedReason">Why not, translated; null when it can.</param>
public sealed record WarehouseDto(
    int Id,
    string Name,
    string NameAr,
    string? NameEn,
    bool IsDefault,
    string Status,
    WarehouseKeeperDto? Keeper,
    int ProductCount,
    decimal? TotalValue,
    int? RunningCountId,
    bool CanDeactivate,
    string? DeactivateBlockedReason);

/// <summary>What deactivating a warehouse would move, and where to (contract M4 §2.3).</summary>
/// <param name="ItemCount">Products with a quantity above zero.</param>
/// <param name="TotalQuantity">Their total quantity.</param>
/// <param name="TotalValue">Their value at cost; null without <c>Inventory.Stock.ViewCost</c>.</param>
/// <param name="KeeperName">The keeper who is taken off; null = none.</param>
/// <param name="Targets">The active warehouses that can receive it, the default first.</param>
public sealed record DeactivateWarehousePreviewDto(
    int ItemCount,
    decimal TotalQuantity,
    decimal? TotalValue,
    string? KeeperName,
    IReadOnlyList<LookupDto> Targets);

/// <summary>Deactivates a warehouse; the target is required when it holds stock.</summary>
public sealed class DeactivateWarehouseRequest
{
    /// <summary>The active warehouse that receives everything.</summary>
    public int? TargetWarehouseId { get; set; }
}

/// <summary>The transfer that emptied the warehouse; both null when it was empty.</summary>
public sealed record DeactivatedWarehouseDto(int? TransferId, string? TransferNumber);

/// <summary>Add or edit a warehouse (contract M4 §2.3). The status never changes here.</summary>
public sealed class SaveWarehouseRequest : ReferenceNameRequest
{
    /// <summary>Longest user id (<c>AspNetUsers.Id</c>).</summary>
    public const int UserIdMaxLength = 450;

    /// <summary>The keeper: an active user who is not a customer or a plumber; null = none.</summary>
    [MaxLength(UserIdMaxLength, ErrorMessage = "Common.TooLong")]
    public string? KeeperUserId { get; set; }

    /// <summary>Makes it the default (taken from the old one); the default can't be unset here.</summary>
    public bool IsDefault { get; set; }
}
