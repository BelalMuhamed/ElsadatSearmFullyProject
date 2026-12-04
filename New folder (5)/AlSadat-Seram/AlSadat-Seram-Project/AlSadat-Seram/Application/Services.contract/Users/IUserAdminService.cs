using Application.DTOs.Files;
using Application.DTOs.Users;
using Domain.Common;

namespace Application.Services.contract.Users;

/// <summary>
/// The users screen (10) and the account actions on another user (contract M1 §2.3). The permission
/// cells of screen 11 are <c>IUserPermissionService</c>.
/// </summary>
public interface IUserAdminService
{
    /// <summary>One page of users with the filters, sorted by name, and the counts of the type tabs.</summary>
    Task<Result<UserListResult>> ListAsync(UserListQuery query, CancellationToken cancellationToken = default);

    /// <summary>
    /// The list as Excel or PDF (D59): the picked rows, one page, or every row with the filters.
    /// 400 <c>Export.UnknownColumn</c> for a column key that isn't on the screen; 400
    /// <c>Export.TooManyRows</c> above the export limit.
    /// </summary>
    Task<Result<FileDownload>> ExportAsync(UserExportQuery query, CancellationToken cancellationToken = default);
}
