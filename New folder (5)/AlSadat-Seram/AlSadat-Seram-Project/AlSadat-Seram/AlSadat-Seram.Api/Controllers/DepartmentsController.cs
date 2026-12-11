using Application.DTOs.Settings;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Settings;
using Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlSadat_Seram.Api.Controllers;

/// <summary>Departments, «الموارد البشرية ← الأقسام» (D100, contract M2 §2.4).</summary>
[Route("api/departments")]
public sealed class DepartmentsController(
    IDepartmentService departments,
    ILocalizationService localization,
    ICurrentUserService currentUser) : BaseApiController(localization, currentUser)
{
    /// <summary>Every department.</summary>
    [HttpGet]
    [Authorize(Policy = DepartmentPermissions.View)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
        => HandleResult(await departments.ListAsync(cancellationToken));

    /// <summary>New department → 201 <c>{ id }</c>.</summary>
    [HttpPost]
    [Authorize(Policy = DepartmentPermissions.Create)]
    public async Task<IActionResult> Add([FromBody] ReferenceNameRequest body, CancellationToken cancellationToken)
        => HandleResult(await departments.AddAsync(body, cancellationToken));

    /// <summary>Renames a department.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = DepartmentPermissions.Update)]
    public async Task<IActionResult> Update(int id, [FromBody] ReferenceNameRequest body, CancellationToken cancellationToken)
        => HandleResult(await departments.UpdateAsync(id, body, cancellationToken));

    /// <summary>Takes a department out of new choices.</summary>
    [HttpPost("{id:int}/deactivate")]
    [Authorize(Policy = DepartmentPermissions.Update)]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken)
        => HandleResult(await departments.SetActiveAsync(id, isActive: false, cancellationToken));

    /// <summary>Puts it back.</summary>
    [HttpPost("{id:int}/activate")]
    [Authorize(Policy = DepartmentPermissions.Update)]
    public async Task<IActionResult> Activate(int id, CancellationToken cancellationToken)
        => HandleResult(await departments.SetActiveAsync(id, isActive: true, cancellationToken));

    /// <summary>Deletes a department nobody is in.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = DepartmentPermissions.Delete)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        => HandleResult(await departments.DeleteAsync(id, cancellationToken));
}
