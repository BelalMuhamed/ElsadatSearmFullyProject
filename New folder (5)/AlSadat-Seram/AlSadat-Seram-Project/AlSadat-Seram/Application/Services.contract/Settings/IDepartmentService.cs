using Application.DTOs.Authorization;
using Application.DTOs.Settings;
using Domain.Common;

namespace Application.Services.contract.Settings;

/// <summary>Departments (D100, contract M2 §2.4).</summary>
public interface IDepartmentService
{
    /// <summary>Every department, inactive ones too, by name.</summary>
    Task<Result<IReadOnlyList<DepartmentDto>>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>New department → 201. 409 <c>Department.NameTaken</c>.</summary>
    Task<Result<CreatedIdDto>> AddAsync(ReferenceNameRequest request, CancellationToken cancellationToken = default);

    /// <summary>Renames a department.</summary>
    Task<Result<CreatedIdDto>> UpdateAsync(int id, ReferenceNameRequest request, CancellationToken cancellationToken = default);

    /// <summary>Hides or shows a department in new choices.</summary>
    Task<Result<CreatedIdDto>> SetActiveAsync(int id, bool isActive, CancellationToken cancellationToken = default);

    /// <summary>Deletes a department nobody is in. 409 <c>Department.InUse</c>.</summary>
    Task<Result<CreatedIdDto>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
