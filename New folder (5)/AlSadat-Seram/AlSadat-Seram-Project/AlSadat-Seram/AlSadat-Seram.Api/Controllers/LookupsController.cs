using Application.DTOs.FinanceDtos;
using Application.DTOs.Inventory;
using Application.DTOs.Parties;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Finance;
using Application.Services.contract.Inventory;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Parties;
using Application.Services.contract.Settings;
using Domain.Common;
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
    IInventoryLookupService inventory,
    ISupplierService suppliers,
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

    /// <summary>The general discounts, for the customer form's empty boxes. Not for a customer's own login.</summary>
    [HttpGet("general-discounts")]
    [Authorize(Policy = PermissionPolicies.CustomerWrite)]
    public async Task<IActionResult> GeneralDiscounts(CancellationToken cancellationToken)
        => HandleResult(await lookups.GeneralDiscountsAsync(cancellationToken));

    /// <summary>The VAT rate a new invoice starts with (contract M6 §2.9). Any signed-in user: the company's own page needs a permission the accountant doesn't have.</summary>
    [HttpGet("vat-rate")]
    public async Task<IActionResult> VatRate(CancellationToken cancellationToken)
        => HandleResult(await lookups.VatRateAsync(cancellationToken));

    /// <summary>Accounts for a form (contract M3 §2.4): <c>purpose</c> = Posting, Payment or Expense.</summary>
    [HttpGet("accounts")]
    public async Task<IActionResult> Accounts([FromQuery] AccountLookupQuery query, CancellationToken cancellationToken)
        => HandleResult(await accounts.LookupAsync(query, cancellationToken));

    /// <summary>Products for a form (contract M4 §2.8): <c>purpose</c> = Sale, Purchase, Transfer or Any.</summary>
    [HttpGet("products")]
    public async Task<IActionResult> Products([FromQuery] ProductLookupQuery query, CancellationToken cancellationToken)
        => HandleResult(await inventory.ProductsAsync(query, cancellationToken));

    /// <summary>Active product categories.</summary>
    [HttpGet("product-categories")]
    public async Task<IActionResult> ProductCategories([FromQuery] int? includeId, CancellationToken cancellationToken)
        => HandleResult(await inventory.ProductCategoriesAsync(includeId, cancellationToken));

    /// <summary>Warehouses, the default first: <c>purpose</c> = Movement (active only) or Any.</summary>
    [HttpGet("warehouses")]
    public async Task<IActionResult> Warehouses([FromQuery] WarehouseLookupPurpose purpose, [FromQuery] int? includeId,
        CancellationToken cancellationToken)
        => HandleResult(await inventory.WarehousesAsync(purpose == 0 ? WarehouseLookupPurpose.Movement : purpose, includeId, cancellationToken));

    /// <summary>Suppliers (contract M6 §2.9): <c>purpose</c> = Purchase (active only) or Any. Holds phones, so it needs a permission.</summary>
    [HttpGet("suppliers")]
    [Authorize(Policy = PermissionPolicies.SupplierLookup)]
    public async Task<IActionResult> Suppliers([FromQuery] SupplierLookupQuery query, CancellationToken cancellationToken)
        => HandleResult(await suppliers.LookupAsync(query, cancellationToken));

    /// <summary>Users for a role (contract M4 §2.8): <c>purpose</c> = Keeper.</summary>
    [HttpGet("users")]
    public async Task<IActionResult> Users([FromQuery] UserLookupQuery query, CancellationToken cancellationToken)
        => HandleResult(await inventory.UsersAsync(query, cancellationToken));
}
