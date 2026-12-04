using AlSadat_Seram.Api.Authentication;
using AlSadat_Seram.Api.Filters;
using Application.DTOs.Authorization;
using Application.DTOs.Users;
using Application.Services.contract.AuthService;
using Application.Services.contract.Badges;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Users;
using Domain.Common;
using Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;

namespace AlSadat_Seram.Api.Controllers;

/// <summary>
/// The signed-in user's own things (contract M1 §2.2). Any signed-in user, no permission code.
/// Permissions (M1-S3); my account, password, preferences and the Sidebar/Topbar numbers (M1-S4).
/// </summary>
[Route("api/me")]
[Authorize]
public sealed class MeController(
    IMeService me,
    IAuthenticationService authentication,
    IBadgeService badges,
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

    /// <summary>My account (screen 7).</summary>
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
        => HandleResult(await me.GetAsync(cancellationToken));

    /// <summary>My username, phone and email; a new username or phone signs me out everywhere.</summary>
    [HttpPut]
    public async Task<IActionResult> Update([FromBody] UpdateMyProfileRequest request, CancellationToken cancellationToken)
    {
        var result = await me.UpdateAsync(request, cancellationToken);
        if (result is { IsSuccess: true, Data.signedOut: true })
            RefreshCookie.Delete(Response);
        return HandleResult(result);
    }

    /// <summary>
    /// My new password; allowed while a password change is required. Answers like a sign-in: the new
    /// session's refresh token goes in the cookie (web) or the body (app).
    /// </summary>
    [HttpPut("password")]
    [AllowWhilePasswordChangeRequired]
    public async Task<IActionResult> ChangePassword([FromBody] ChangeMyPasswordRequest request, CancellationToken cancellationToken)
    {
        var result = await authentication.ChangePasswordAsync(
            RequireCurrentUserId(), request, _currentUser.IpAddress ?? "unknown", cancellationToken);
        RefreshCookie.Issue(Response, result, toBody: request.client == LoginClient.App);
        return HandleResult(result);
    }

    /// <summary>Every Sidebar and Topbar number in one call.</summary>
    [HttpGet("badges")]
    public async Task<IActionResult> Badges(CancellationToken cancellationToken)
        => HandleResult(await badges.GetAsync(cancellationToken));

    /// <summary>My settings (screen 7); the defaults when I never saved any.</summary>
    [HttpGet("preferences")]
    public async Task<IActionResult> Preferences(CancellationToken cancellationToken)
        => HandleResult(await me.GetPreferencesAsync(cancellationToken));

    /// <summary>Saves the settings sent; the rest stay as they are.</summary>
    [HttpPut("preferences")]
    public async Task<IActionResult> UpdatePreferences([FromBody] UpdateMyPreferencesRequest request, CancellationToken cancellationToken)
        => HandleResult(await me.UpdatePreferencesAsync(request, cancellationToken));
}
