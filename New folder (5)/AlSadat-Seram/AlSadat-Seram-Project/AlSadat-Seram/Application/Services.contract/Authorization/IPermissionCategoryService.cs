using Application.DTOs.Authorization;
using Domain.Common;

namespace Application.Services.contract.Authorization;

/// <summary>
/// Permission categories, screens 12 and 13 (contract M1 §2.5). Nobody edits their own category, and
/// nobody grants — or edits a category holding — a permission they don't hold, except the super admin
/// (D65). A saved change reaches the category's users at their next request (D3) with a notification.
/// </summary>
public interface IPermissionCategoryService
{
    /// <summary>Every category with its user and permission counts (no paging: they are few).</summary>
    Task<Result<IReadOnlyList<PermissionCategoryListItemDto>>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>One category, with the cells the caller may tick. 404 <c>Category.NotFound</c>.</summary>
    Task<Result<PermissionCategoryDetailsDto>> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>New category. 409 <c>Category.NameTaken</c>; 400 <c>Permission.Unknown</c>; 403 <c>Permission.CannotGrantUnheld</c>.</summary>
    Task<Result<CreatedIdDto>> CreateAsync(PermissionCategoryRequest request, CancellationToken cancellationToken = default);

    /// <summary>What saving these cells would add, remove and whom it reaches; nothing is saved.</summary>
    Task<Result<PermissionCategoryPreviewDto>> PreviewAsync(int id, PermissionCategoryPreviewRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves name, description and cells. 409 <c>Common.ConcurrencyConflict</c> when the version moved;
    /// 400 <c>Category.CannotEditOwn</c>; 403 <c>Permission.CannotGrantUnheld</c>.
    /// </summary>
    Task<Result<CreatedIdDto>> UpdateAsync(int id, UpdatePermissionCategoryRequest request, CancellationToken cancellationToken = default);

    /// <summary>Deletes a category nobody is on. 409 <c>Category.InUse</c>.</summary>
    Task<Result<CreatedIdDto>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
