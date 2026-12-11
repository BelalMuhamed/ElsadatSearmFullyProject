using Application.DTOs.Authorization;
using Application.DTOs.Settings;
using Domain.Common;

namespace Application.Services.contract.Settings;

/// <summary>Leave types (screen 77, contract M2 §2.3).</summary>
public interface ILeaveTypeService
{
    /// <summary>Every leave type, inactive ones too, by name.</summary>
    Task<Result<IReadOnlyList<LeaveTypeDto>>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>New leave type → 201. 409 <c>LeaveType.NameTaken</c>.</summary>
    Task<Result<CreatedIdDto>> AddAsync(LeaveTypeRequest request, CancellationToken cancellationToken = default);

    /// <summary>Edits a leave type.</summary>
    Task<Result<CreatedIdDto>> UpdateAsync(int id, LeaveTypeRequest request, CancellationToken cancellationToken = default);

    /// <summary>Hides or shows a leave type in new choices.</summary>
    Task<Result<CreatedIdDto>> SetActiveAsync(int id, bool isActive, CancellationToken cancellationToken = default);

    /// <summary>Deletes a leave type nothing uses. 409 <c>LeaveType.InUse</c>.</summary>
    Task<Result<CreatedIdDto>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
