using Application.DTOs.Authorization;
using Domain.Common;

namespace Application.Services.contract.Authorization;

/// <summary>A user asks for one permission; the approvals center decides (contract M1 §1.6, §2.6).</summary>
public interface IPermissionRequestService
{
    /// <summary>
    /// Opens a <c>PermissionRequest</c> for the caller. 400 <c>Permission.Unknown</c>; 409
    /// <c>Permission.AlreadyHeld</c> or <c>Approval.AlreadyPending</c>.
    /// </summary>
    Task<Result<PermissionRequestCreatedDto>> SubmitAsync(CreatePermissionRequest request, CancellationToken cancellationToken = default);
}
