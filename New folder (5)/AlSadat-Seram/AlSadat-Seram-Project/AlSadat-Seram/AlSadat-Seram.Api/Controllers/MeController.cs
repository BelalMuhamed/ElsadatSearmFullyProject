using AlSadat_Seram.Api.Filters;
using Application.DTOs.Authorization;
using Application.DTOs.Users;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Users;
using Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;

namespace AlSadat_Seram.Api.Controllers;

/// <summary>
/// The signed-in user's own things (contract M1 §2.2). Any signed-in user, no permission code.
/// Permissions (M1-S3) and preferences (M1-S4); the profile, password and badges follow in M1-S4.
/// </summary>
[Route("api/me")]
[Authorize]
public sealed class MeController(
    IMeService me,
    ILocalizationService localization,
    ICurrentUserService currentUser) : BaseApiController(localization, currentUser)
{
    private readonly ICurrentUserService _currentUser = currentUser;

    /// <summary>What I may do: the frontend's sidebar and buttons read it (D51).</summary>
    [HttpGet("permissions")]
    [AllowWhilePasswordChangeRequired]
    public IActionResult Permissions()
    {
        // The token validation always sets it on an authorized request (D76).
        var access = _currentUser.Access!;
        var permissions = access.IsSuperAdmin ? [] : access.Permissions.Order(StringComparer.Ordinal).ToList();

        return HandleResult(Result<MyPermissionsDto>.Success(
            new MyPermissionsDto(access.IsSuperAdmin, access.MustChangePassword, permissions), HttpStatusCode.OK));
    }

    /// <summary>My settings (screen 7); the defaults when I never saved any.</summary>
    [HttpGet("preferences")]
    public async Task<IActionResult> Preferences(CancellationToken cancellationToken)
        => HandleResult(await me.GetPreferencesAsync(cancellationToken));

    /// <summary>Saves the settings sent; the rest stay as they are.</summary>
    [HttpPut("preferences")]
    public async Task<IActionResult> UpdatePreferences([FromBody] UpdateMyPreferencesRequest request, CancellationToken cancellationToken)
        => HandleResult(await me.UpdatePreferencesAsync(request, cancellationToken));
}
