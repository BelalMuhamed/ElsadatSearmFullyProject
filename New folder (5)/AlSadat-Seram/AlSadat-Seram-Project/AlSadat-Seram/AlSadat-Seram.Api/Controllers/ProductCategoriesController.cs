using Application.DTOs.Settings;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Inventory;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlSadat_Seram.Api.Controllers;

/// <summary>Product categories, the «التصنيفات» tab of screen 31 (contract M4 §2.2).</summary>
[Route("api/product-categories")]
public sealed class ProductCategoriesController(
    IProductCategoryService categories,
    ILocalizationService localization,
    ICurrentUserService currentUser) : BaseApiController(localization, currentUser)
{
    /// <summary>Every category with its product count.</summary>
    [HttpGet]
    [Authorize(Policy = PermissionPolicies.ProductCategoryListRead)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
        => HandleResult(await categories.ListAsync(cancellationToken));

    /// <summary>New category → 201 <c>{ id }</c>.</summary>
    [HttpPost]
    [Authorize(Policy = InventoryPermissions.ProductCategoriesManage)]
    public async Task<IActionResult> Add([FromBody] ReferenceNameRequest body, CancellationToken cancellationToken)
        => HandleResult(await categories.AddAsync(body, cancellationToken));

    /// <summary>Renames a category.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = InventoryPermissions.ProductCategoriesManage)]
    public async Task<IActionResult> Update(int id, [FromBody] ReferenceNameRequest body, CancellationToken cancellationToken)
        => HandleResult(await categories.UpdateAsync(id, body, cancellationToken));

    /// <summary>Takes a category out of new products.</summary>
    [HttpPost("{id:int}/deactivate")]
    [Authorize(Policy = InventoryPermissions.ProductCategoriesManage)]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken)
        => HandleResult(await categories.SetActiveAsync(id, isActive: false, cancellationToken));

    /// <summary>Puts it back.</summary>
    [HttpPost("{id:int}/activate")]
    [Authorize(Policy = InventoryPermissions.ProductCategoriesManage)]
    public async Task<IActionResult> Activate(int id, CancellationToken cancellationToken)
        => HandleResult(await categories.SetActiveAsync(id, isActive: true, cancellationToken));

    /// <summary>Deletes a category no product uses.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = InventoryPermissions.ProductCategoriesManage)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        => HandleResult(await categories.DeleteAsync(id, cancellationToken));
}
