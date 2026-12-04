using Application.CommonPagination;
using Application.DTOs.Authorization;
using Domain.Common;

namespace Application.Services.contract.Authorization;

/// <summary>
/// One user's permissions, screen 11 (contract M1 §2.3). Nobody changes their own permissions or
/// category, a super admin's account is changed only by a super admin, and nobody hands out a
/// permission they don't hold (D65). A change reaches the user at their next request (D3).
/// </summary>
public interface IUserPermissionService
{
    /// <summary>The user's cells with their source. 404 <c>User.NotFound</c>.</summary>
    Task<Result<UserPermissionsDto>> GetAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces the user's exceptions (useless ones dropped). 400 <c>User.CannotEditSelf</c>,
    /// <c>Permission.Unknown</c>, <c>Permission.BaselineCannotBeRevoked</c>; 403
    /// <c>Permission.CannotGrantUnheld</c>; 409 <c>Common.ConcurrencyConflict</c>.
    /// </summary>
    Task<Result<UserPermissionsDto>> UpdateAsync(string userId, UpdateUserPermissionsRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Moves the user to another category; exceptions that no longer change anything are dropped.
    /// 400 <c>User.CannotEditSelf</c>; 404 <c>Category.NotFound</c>; 403 <c>Permission.CannotGrantUnheld</c>.
    /// </summary>
    Task<Result<UserPermissionsDto>> ChangeCategoryAsync(string userId, ChangeUserCategoryRequest request, CancellationToken cancellationToken = default);

    /// <summary>Who changed the user's permissions or category, newest first.</summary>
    Task<Result<PagedResult<UserPermissionHistoryItemDto>>> HistoryAsync(string userId, PageRequest page, CancellationToken cancellationToken = default);
}
