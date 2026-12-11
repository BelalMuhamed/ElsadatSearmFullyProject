using Application.CommonPagination;
using Application.DTOs.Audit;
using Application.DTOs.Files;
using Domain.Common;

namespace Application.Services.contract.AuditTrail;

/// <summary>Reading the change log (screen 78, contract M2 §2.6). Nothing here changes it (D30).</summary>
public interface IChangeLogService
{
    /// <summary>The lines that match, newest first. 400 <c>ChangeLog.InvalidPeriod</c>.</summary>
    Task<Result<PagedResult<ChangeLogItemDto>>> ListAsync(ChangeLogQuery query, CancellationToken cancellationToken = default);

    /// <summary>The people and screens that have lines.</summary>
    Task<Result<ChangeLogFilterListsDto>> FiltersAsync(CancellationToken cancellationToken = default);

    /// <summary>The matching lines as Excel or PDF; more than 5000 → 400 (D45).</summary>
    Task<Result<FileDownload>> ExportAsync(ChangeLogExportQuery query, CancellationToken cancellationToken = default);
}
