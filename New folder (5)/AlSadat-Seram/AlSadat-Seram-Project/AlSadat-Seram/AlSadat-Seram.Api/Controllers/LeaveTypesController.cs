using Application.DTOs.Settings;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Settings;
using Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlSadat_Seram.Api.Controllers;

/// <summary>Leave types, screen 77 (contract M2 §2.3).</summary>
[Route("api/leave-types")]
public sealed class LeaveTypesController(
    ILeaveTypeService leaveTypes,
    ILocalizationService localization,
    ICurrentUserService currentUser) : BaseApiController(localization, currentUser)
{
    /// <summary>Every leave type.</summary>
    [HttpGet]
    [Authorize(Policy = AdminPermissions.LeaveTypesView)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
        => HandleResult(await leaveTypes.ListAsync(cancellationToken));

    /// <summary>New leave type → 201 <c>{ id }</c>.</summary>
    [HttpPost]
    [Authorize(Policy = AdminPermissions.LeaveTypesCreate)]
    public async Task<IActionResult> Add([FromBody] LeaveTypeRequest body, CancellationToken cancellationToken)
        => HandleResult(await leaveTypes.AddAsync(body, cancellationToken));

    /// <summary>Edits a leave type.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = AdminPermissions.LeaveTypesUpdate)]
    public async Task<IActionResult> Update(int id, [FromBody] LeaveTypeRequest body, CancellationToken cancellationToken)
        => HandleResult(await leaveTypes.UpdateAsync(id, body, cancellationToken));

    /// <summary>Takes a leave type out of new choices.</summary>
    [HttpPost("{id:int}/deactivate")]
    [Authorize(Policy = AdminPermissions.LeaveTypesUpdate)]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken)
        => HandleResult(await leaveTypes.SetActiveAsync(id, isActive: false, cancellationToken));

    /// <summary>Puts it back.</summary>
    [HttpPost("{id:int}/activate")]
    [Authorize(Policy = AdminPermissions.LeaveTypesUpdate)]
    public async Task<IActionResult> Activate(int id, CancellationToken cancellationToken)
        => HandleResult(await leaveTypes.SetActiveAsync(id, isActive: true, cancellationToken));

    /// <summary>Deletes a leave type nothing uses.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = AdminPermissions.LeaveTypesDelete)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        => HandleResult(await leaveTypes.DeleteAsync(id, cancellationToken));
}
