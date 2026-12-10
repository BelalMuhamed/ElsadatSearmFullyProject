using Application.DTOs.Authorization;
using Application.Services.contract.Authorization;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlSadat_Seram.Api.Controllers;

/// <summary>Permission categories, screens 12 and 13 (contract M1 §2.5).</summary>
[Route("api/permission-categories")]
public sealed class PermissionCategoriesController(
    IPermissionCategoryService categories,
    ILocalizationService localization,
    ICurrentUserService currentUser) : BaseApiController(localization, currentUser)
{
    /// <summary>Every category with its counts; the users list reads it too, for its filter (D89).</summary>
    [HttpGet]
    [Authorize(Policy = PermissionPolicies.CategoryListRead)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
        => HandleResult(await categories.ListAsync(cancellationToken));

    /// <summary>One category for its edit screen, with the cells the caller may tick.</summary>
    [HttpGet("{id:int}")]
    [Authorize(Policy = AdminPermissions.PermissionCategoriesView)]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken)
        => HandleResult(await categories.GetAsync(id, cancellationToken));

    /// <summary>New category → 201 <c>{ id }</c>.</summary>
    [HttpPost]
    [Authorize(Policy = AdminPermissions.PermissionCategoriesCreate)]
    public async Task<IActionResult> Create([FromBody] PermissionCategoryRequest body, CancellationToken cancellationToken)
        => HandleResult(await categories.CreateAsync(body, cancellationToken));

    /// <summary>What saving these cells would change; nothing is saved.</summary>
    [HttpPost("{id:int}/preview")]
    [Authorize(Policy = AdminPermissions.PermissionCategoriesUpdate)]
    public async Task<IActionResult> Preview(int id, [FromBody] PermissionCategoryPreviewRequest body, CancellationToken cancellationToken)
        => HandleResult(await categories.PreviewAsync(id, body, cancellationToken));

    /// <summary>Saves the category; its users get the change at their next request.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = AdminPermissions.PermissionCategoriesUpdate)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdatePermissionCategoryRequest body, CancellationToken cancellationToken)
        => HandleResult(await categories.UpdateAsync(id, body, cancellationToken));

    /// <summary>Deletes a category nobody is on.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = AdminPermissions.PermissionCategoriesDelete)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        => HandleResult(await categories.DeleteAsync(id, cancellationToken));
}
