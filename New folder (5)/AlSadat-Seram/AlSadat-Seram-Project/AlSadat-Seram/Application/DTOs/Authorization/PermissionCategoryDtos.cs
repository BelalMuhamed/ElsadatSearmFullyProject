using Domain.Common;
using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Authorization;

/// <summary>A row of screen 12 (contract M1 §2.5).</summary>
/// <param name="baselineOnly">Holds nothing beyond the locked baseline.</param>
/// <param name="forNewAccounts">New accounts of some type start in it, so it can't be deleted.</param>
public sealed record PermissionCategoryListItemDto(
    int id, string name, string? description, int userCount, int permissionCount, bool baselineOnly, bool forNewAccounts);

/// <summary>One category for its edit screen (13).</summary>
/// <param name="rowVersion">Send it back on save; someone else's save in between → 409.</param>
/// <param name="editable">The cells you may tick (D65): what you hold; none when it is your own category.</param>
public sealed record PermissionCategoryDetailsDto(
    int id, string nameAr, string? nameEn, string? description,
    IReadOnlyList<int> permissionIds, int userCount, int sensitiveCount, string rowVersion,
    IReadOnlyList<int> editable);

/// <summary>New category (screen 13). <c>copyFromId</c> is only what the screen filled the cells from.</summary>
public class PermissionCategoryRequest
{
    [Required(ErrorMessage = "Common.Required")]
    [MaxLength(ILocalizedName.MaxLength, ErrorMessage = "Common.TooLong")]
    public string nameAr { get; set; } = string.Empty;

    [MaxLength(ILocalizedName.MaxLength, ErrorMessage = "Common.TooLong")]
    public string? nameEn { get; set; }

    [MaxLength(Domain.Entities.Authorization.PermissionCategory.DescriptionMaxLength, ErrorMessage = "Common.TooLong")]
    public string? description { get; set; }

    public int? copyFromId { get; set; }

    [Required(ErrorMessage = "Common.Required")]
    public List<int> permissionIds { get; set; } = [];
}

/// <summary>Saving a category: the whole new state plus the version it was read at.</summary>
public sealed class UpdatePermissionCategoryRequest : PermissionCategoryRequest
{
    [Required(ErrorMessage = "Common.Required")]
    public string rowVersion { get; set; } = string.Empty;
}

/// <summary>The cells the category would hold.</summary>
public sealed class PermissionCategoryPreviewRequest
{
    [Required(ErrorMessage = "Common.Required")]
    public List<int> permissionIds { get; set; } = [];
}

/// <summary>«هتضيف 4 وتشيل 2، وده هيأثر على 7 مستخدمين» — nothing saved.</summary>
public sealed record PermissionCategoryPreviewDto(
    IReadOnlyList<int> added, IReadOnlyList<int> removed, int affectedUsers, IReadOnlyList<int> sensitiveAdded);

/// <summary>The id of a new category.</summary>
public sealed record CreatedIdDto(int id);
