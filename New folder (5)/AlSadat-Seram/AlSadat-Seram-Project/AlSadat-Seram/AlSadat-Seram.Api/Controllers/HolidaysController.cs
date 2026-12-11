using Application.DTOs.Settings;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Settings;
using Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace AlSadat_Seram.Api.Controllers;

/// <summary>Public holidays, screen 77 (contract M2 §2.3).</summary>
[Route("api/holidays")]
public sealed class HolidaysController(
    IHolidayService holidays,
    ILocalizationService localization,
    ICurrentUserService currentUser) : BaseApiController(localization, currentUser)
{
    private const int MinYear = 2000;
    private const int MaxYear = 2100;

    /// <summary>The holidays with a day in the year; without one, this year's.</summary>
    [HttpGet]
    [Authorize(Policy = AdminPermissions.LeaveTypesView)]
    public async Task<IActionResult> List(
        [FromQuery, Range(MinYear, MaxYear, ErrorMessage = "Common.InvalidValue")] int? year, CancellationToken cancellationToken)
        => HandleResult(await holidays.ListAsync(year, cancellationToken));

    /// <summary>New holiday → 201 <c>{ id }</c>.</summary>
    [HttpPost]
    [Authorize(Policy = AdminPermissions.LeaveTypesCreate)]
    public async Task<IActionResult> Add([FromBody] HolidayRequest body, CancellationToken cancellationToken)
        => HandleResult(await holidays.AddAsync(body, cancellationToken));

    /// <summary>Edits a holiday.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = AdminPermissions.LeaveTypesUpdate)]
    public async Task<IActionResult> Update(int id, [FromBody] HolidayRequest body, CancellationToken cancellationToken)
        => HandleResult(await holidays.UpdateAsync(id, body, cancellationToken));

    /// <summary>Deletes a holiday.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = AdminPermissions.LeaveTypesDelete)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        => HandleResult(await holidays.DeleteAsync(id, cancellationToken));
}
