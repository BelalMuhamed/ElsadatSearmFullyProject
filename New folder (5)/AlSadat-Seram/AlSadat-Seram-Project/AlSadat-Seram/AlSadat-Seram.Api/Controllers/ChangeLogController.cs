using Application.DTOs.Audit;
using Application.Services.contract.AuditTrail;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlSadat_Seram.Api.Controllers;

/// <summary>The change log, screen 78 (contract M2 §2.6). It is never edited or deleted (D30).</summary>
[Route("api/change-log")]
public sealed class ChangeLogController(
    IChangeLogService changeLog,
    ILocalizationService localization,
    ICurrentUserService currentUser) : BaseApiController(localization, currentUser)
{
    /// <summary>The lines that match, newest first.</summary>
    [HttpGet]
    [Authorize(Policy = AdminPermissions.ChangeLogView)]
    public async Task<IActionResult> List([FromQuery] ChangeLogQuery query, CancellationToken cancellationToken)
        => HandleResult(await changeLog.ListAsync(query, cancellationToken));

    /// <summary>The people and screens to filter by.</summary>
    [HttpGet("filters")]
    [Authorize(Policy = AdminPermissions.ChangeLogView)]
    public async Task<IActionResult> Filters(CancellationToken cancellationToken)
        => HandleResult(await changeLog.FiltersAsync(cancellationToken));

    /// <summary>The matching lines as Excel or PDF.</summary>
    [HttpGet("export")]
    [Authorize(Policy = AdminPermissions.ChangeLogExport)]
    public async Task<IActionResult> Export([FromQuery] ChangeLogExportQuery query, CancellationToken cancellationToken)
        => HandleFile(await changeLog.ExportAsync(query, cancellationToken));
}
