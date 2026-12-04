using Application.CommonPagination;
using Application.DTOs.Authorization;
using Application.DTOs.Users;
using Application.Services.contract.Authorization;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Users;
using Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlSadat_Seram.Api.Controllers;

/// <summary>
/// Users (contract M1 §2.3): the list of screen 10 and its export, and the permission endpoints of
/// screen 11, suspend/reactivate, ending a user's sessions and the temporary password.
/// </summary>
[Route("api/users")]
public sealed class UsersController(
    IUserAdminService users,
    IUserPermissionService userPermissions,
    ILocalizationService localization,
    ICurrentUserService currentUser) : BaseApiController(localization, currentUser)
{
    /// <summary>One page of users with the tab counts (screen 10).</summary>
    [HttpGet]
    [Authorize(Policy = AdminPermissions.UsersView)]
    public async Task<IActionResult> List([FromQuery] UserListQuery query, CancellationToken cancellationToken)
        => HandleResult(await users.ListAsync(query, cancellationToken));

    /// <summary>The list as Excel or PDF (D59).</summary>
    [HttpGet("export")]
    [Authorize(Policy = AdminPermissions.UsersExport)]
    public async Task<IActionResult> Export([FromQuery] UserExportQuery query, CancellationToken cancellationToken)
        => HandleFile(await users.ExportAsync(query, cancellationToken));

    /// <summary>Suspends the account with a reason; every session ends at once.</summary>
    [HttpPost("{id}/suspend")]
    [Authorize(Policy = AdminPermissions.UsersDelete)]
    public async Task<IActionResult> Suspend(string id, [FromBody] SuspendUserRequest body, CancellationToken cancellationToken)
        => HandleResult(await users.SuspendAsync(id, body, cancellationToken));

    /// <summary>Lets a suspended account sign in again.</summary>
    [HttpPost("{id}/reactivate")]
    [Authorize(Policy = AdminPermissions.UsersDelete)]
    public async Task<IActionResult> Reactivate(string id, CancellationToken cancellationToken)
        => HandleResult(await users.ReactivateAsync(id, cancellationToken));

    /// <summary>Signs the user out of every device.</summary>
    [HttpPost("{id}/revoke-sessions")]
    [Authorize(Policy = AdminPermissions.UsersDelete)]
    public async Task<IActionResult> RevokeSessions(string id, CancellationToken cancellationToken)
        => HandleResult(await users.RevokeSessionsAsync(id, cancellationToken));

    /// <summary>A one-time password for the user, shown once (D66); closes their pending reset request.</summary>
    [HttpPost("{id}/temporary-password")]
    [Authorize(Policy = AdminPermissions.PasswordResetsApprove)]
    public async Task<IActionResult> TemporaryPassword(string id, CancellationToken cancellationToken)
        => HandleResult(await users.CreateTemporaryPasswordAsync(id, cancellationToken));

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
