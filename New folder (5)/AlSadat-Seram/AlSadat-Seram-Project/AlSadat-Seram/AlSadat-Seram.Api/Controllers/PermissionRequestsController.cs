using Application.DTOs.Authorization;
using Application.Services.contract.Authorization;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.LocalizationService;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlSadat_Seram.Api.Controllers;

/// <summary>
/// «اطلب الصلاحية», screen 14 (contract M1 §2.6). Any signed-in user may ask; the approvals center
/// (<c>api/approvals</c>) decides.
/// </summary>
[Route("api/permission-requests")]
[Authorize]
public sealed class PermissionRequestsController(
    IPermissionRequestService permissionRequests,
    ILocalizationService localization,
    ICurrentUserService currentUser) : BaseApiController(localization, currentUser)
{
    /// <summary>Asks for one permission → 201 <c>{ approvalRequestId }</c>.</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreatePermissionRequest body, CancellationToken cancellationToken)
        => HandleResult(await permissionRequests.SubmitAsync(body, cancellationToken));
}
