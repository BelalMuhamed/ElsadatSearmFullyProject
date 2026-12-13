using Application.DTOs.FinanceDtos;
using Application.DTOs.Settings;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Finance;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlSadat_Seram.Api.Controllers;

/// <summary>The chart of accounts, screen 39 (contract M3 §2.1). Accounts are never deleted (D111).</summary>
[Route("api/accounts")]
public sealed class AccountsController(
    IAccountService accounts,
    ILocalizationService localization,
    ICurrentUserService currentUser) : BaseApiController(localization, currentUser)
{
    /// <summary>Every account, flat in code order, with balances; <paramref name="search"/> keeps the matches and their parents.</summary>
    [HttpGet("tree")]
    [Authorize(Policy = AccountingPermissions.AccountsView)]
    public async Task<IActionResult> Tree([FromQuery] string? search, CancellationToken cancellationToken)
        => HandleResult(await accounts.TreeAsync(search, cancellationToken));

    /// <summary>The tree as Excel or PDF.</summary>
    [HttpGet("tree/export")]
    [Authorize(Policy = AccountingPermissions.AccountsExport)]
    public async Task<IActionResult> Export([FromQuery] AccountTreeExportQuery query, CancellationToken cancellationToken)
        => HandleFile(await accounts.ExportTreeAsync(query, cancellationToken));

    /// <summary>One account's panel.</summary>
    [HttpGet("{id:int}")]
    [Authorize(Policy = AccountingPermissions.AccountsView)]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken)
        => HandleResult(await accounts.GetAsync(id, cancellationToken));

    /// <summary>The account's movement in a period with the running balance; a parent covers its sub-accounts.</summary>
    [HttpGet("{id:int}/statement")]
    [Authorize(Policy = AccountingPermissions.AccountsView)]
    public async Task<IActionResult> Statement(int id, [FromQuery] AccountStatementQuery query, CancellationToken cancellationToken)
        => HandleResult(await accounts.GetStatementAsync(id, query.From, query.To, query, cancellationToken));

    /// <summary>The statement as Excel or PDF.</summary>
    [HttpGet("{id:int}/statement/export")]
    [Authorize(Policy = AccountingPermissions.AccountsExport)]
    public async Task<IActionResult> ExportStatement(int id, [FromQuery] AccountStatementExportQuery query, CancellationToken cancellationToken)
        => HandleFile(await accounts.ExportStatementAsync(id, query, cancellationToken));

    /// <summary>The statement printed on A4.</summary>
    [HttpGet("{id:int}/statement/print")]
    [Authorize(Policy = AccountingPermissions.AccountsView)]
    public async Task<IActionResult> PrintStatement(int id, [FromQuery] AccountStatementPrintQuery query, CancellationToken cancellationToken)
        => HandleFile(await accounts.PrintStatementAsync(id, query, cancellationToken));

    /// <summary>A sub-account; the server picks its code and type.</summary>
    [HttpPost]
    [Authorize(Policy = AccountingPermissions.AccountsCreate)]
    public async Task<IActionResult> Create([FromBody] CreateAccountRequest request, CancellationToken cancellationToken)
        => HandleResult(await accounts.CreateAsync(request, cancellationToken));

    /// <summary>New names (system accounts too).</summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = AccountingPermissions.AccountsUpdate)]
    public async Task<IActionResult> Rename(int id, [FromBody] ReferenceNameRequest request, CancellationToken cancellationToken)
        => HandleResult(await accounts.RenameAsync(id, request, cancellationToken));

    /// <summary>Stops new entries on the account.</summary>
    [HttpPost("{id:int}/deactivate")]
    [Authorize(Policy = AccountingPermissions.AccountsUpdate)]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken)
        => HandleResult(await accounts.DeactivateAsync(id, cancellationToken));

    /// <summary>The account takes entries again.</summary>
    [HttpPost("{id:int}/activate")]
    [Authorize(Policy = AccountingPermissions.AccountsUpdate)]
    public async Task<IActionResult> Activate(int id, CancellationToken cancellationToken)
        => HandleResult(await accounts.ActivateAsync(id, cancellationToken));
}
