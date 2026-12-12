using Application.DTOs.FinanceDtos;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Finance;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlSadat_Seram.Api.Controllers;

/// <summary>
/// The choices every module's forms offer (contract M2 §2.5). Any signed-in user: they hold names only.
/// </summary>
[Route("api/lookups")]
[Authorize]
public sealed class LookupsController(
    ILookupService lookups,
    IAccountService accounts,
    ILocalizationService localization,
    ICurrentUserService currentUser) : BaseApiController(localization, currentUser)
{
    /// <summary>Governorates and their cities.</summary>
    [HttpGet("regions")]
    public async Task<IActionResult> Regions([FromQuery] int? includeCityId, CancellationToken cancellationToken)
        => HandleResult(await lookups.RegionsAsync(includeCityId, cancellationToken));

    /// <summary>Leave types.</summary>
    [HttpGet("leave-types")]
    public async Task<IActionResult> LeaveTypes([FromQuery] int? includeId, CancellationToken cancellationToken)
        => HandleResult(await lookups.LeaveTypesAsync(includeId, cancellationToken));

    /// <summary>Departments.</summary>
    [HttpGet("departments")]
    public async Task<IActionResult> Departments([FromQuery] int? includeId, CancellationToken cancellationToken)
        => HandleResult(await lookups.DepartmentsAsync(includeId, cancellationToken));

    /// <summary>Accounts for a form (contract M3 §2.4): <c>purpose</c> = Posting, Payment or Expense.</summary>
    [HttpGet("accounts")]
    public async Task<IActionResult> Accounts([FromQuery] AccountLookupQuery query, CancellationToken cancellationToken)
        => HandleResult(await accounts.LookupAsync(query, cancellationToken));
}
