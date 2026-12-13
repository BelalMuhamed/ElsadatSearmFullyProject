using Application.DTOs.FinanceDtos;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Finance;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlSadat_Seram.Api.Controllers;

/// <summary>Manual journal entries, screen 38 and the journal list (contract M3 §2.3, D108–D110).</summary>
[Route("api/journal-entries")]
public sealed class JournalEntriesController(
    IJournalEntryService entries,
    ILocalizationService localization,
    ICurrentUserService currentUser) : BaseApiController(localization, currentUser)
{
    /// <summary>The journal, newest first.</summary>
    [HttpGet]
    [Authorize(Policy = AccountingPermissions.JournalEntriesView)]
    public async Task<IActionResult> List([FromQuery] JournalEntryFilters filters, CancellationToken cancellationToken)
        => HandleResult(await entries.ListAsync(filters, cancellationToken));

    /// <summary>The journal as Excel or PDF: one row per entry or per line.</summary>
    [HttpGet("export")]
    [Authorize(Policy = AccountingPermissions.JournalEntriesExport)]
    public async Task<IActionResult> Export([FromQuery] JournalEntryExportQuery query, CancellationToken cancellationToken)
        => HandleFile(await entries.ExportAsync(query, cancellationToken));

    /// <summary>One entry with its lines and what the caller may do with it.</summary>
    [HttpGet("{id:int}")]
    [Authorize(Policy = AccountingPermissions.JournalEntriesView)]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken)
        => HandleResult(await entries.GetAsync(id, cancellationToken));

    /// <summary>A new draft, or saved and posted when <c>post</c> is true (that also needs the post permission).</summary>
    [HttpPost]
    [Authorize(Policy = AccountingPermissions.JournalEntriesCreate)]
    public async Task<IActionResult> Create([FromBody] SaveJournalEntryRequest request, CancellationToken cancellationToken)
        => HandleResult(await entries.CreateAsync(request, cancellationToken));

    /// <summary>A draft's new content; its lines are replaced.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = AccountingPermissions.JournalEntriesCreate)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateJournalEntryRequest request, CancellationToken cancellationToken)
        => HandleResult(await entries.UpdateAsync(id, request, cancellationToken));

    /// <summary>Deletes a draft.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = AccountingPermissions.JournalEntriesCreate)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        => HandleResult(await entries.DeleteAsync(id, cancellationToken));

    /// <summary>Posts a draft: it takes its <c>JE-</c> number.</summary>
    [HttpPost("{id:int}/post")]
    [Authorize(Policy = AccountingPermissions.JournalEntriesPost)]
    public async Task<IActionResult> Post(int id, [FromBody] PostJournalEntryRequest request, CancellationToken cancellationToken)
        => HandleResult(await entries.PostAsync(id, request, cancellationToken));

    /// <summary>Reverses a posted manual entry with a new entry dated today.</summary>
    [HttpPost("{id:int}/reverse")]
    [Authorize(Policy = AccountingPermissions.JournalEntriesReverse)]
    public async Task<IActionResult> Reverse(int id, [FromBody] ReverseJournalEntryRequest request, CancellationToken cancellationToken)
        => HandleResult(await entries.ReverseAsync(id, request, cancellationToken));
}
