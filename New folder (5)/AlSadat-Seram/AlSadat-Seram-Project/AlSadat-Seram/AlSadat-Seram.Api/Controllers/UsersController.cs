using Application.CommonPagination;
using Application.DTOs.Authorization;
using Application.Services.contract.Authorization;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlSadat_Seram.Api.Controllers;

/// <summary>
/// Users (contract M1 §2.3). M1-S3 brings the permission endpoints of screen 11; the list, suspend,
/// sessions and temporary password come in M1-S4 (D74).
/// </summary>
[Route("api/users")]
public sealed class UsersController(
    IUserPermissionService userPermissions,
    ILocalizationService localization,
    ICurrentUserService currentUser) : BaseApiController(localization, currentUser)
{
    /// <summary>The user's permission cells with their source and what the caller may change.</summary>
    [HttpGet("{id}/permissions")]
    [Authorize(Policy = AdminPermissions.UserPermissionsView)]
    public async Task<IActionResult> GetPermissions(string id, CancellationToken cancellationToken)
        => HandleResult(await userPermissions.GetAsync(id, cancellationToken));

    /// <summary>Replaces the user's exceptions to their category.</summary>
    [HttpPut("{id}/permissions")]
    [Authorize(Policy = AdminPermissions.UserPermissionsUpdate)]
    public async Task<IActionResult> UpdatePermissions(string id, [FromBody] UpdateUserPermissionsRequest body, CancellationToken cancellationToken)
        => HandleResult(await userPermissions.UpdateAsync(id, body, cancellationToken));

    /// <summary>Who changed the user's permissions or category, newest first.</summary>
    [HttpGet("{id}/permissions/history")]
    [Authorize(Policy = AdminPermissions.UserPermissionsView)]
    public async Task<IActionResult> PermissionHistory(string id, [FromQuery] PageRequest paging, CancellationToken cancellationToken)
        => HandleResult(await userPermissions.HistoryAsync(id, paging, cancellationToken));

    /// <summary>Moves the user to another category.</summary>
    [HttpPut("{id}/category")]
    [Authorize(Policy = AdminPermissions.UsersUpdate)]
    public async Task<IActionResult> ChangeCategory(string id, [FromBody] ChangeUserCategoryRequest body, CancellationToken cancellationToken)
        => HandleResult(await userPermissions.ChangeCategoryAsync(id, body, cancellationToken));
}
