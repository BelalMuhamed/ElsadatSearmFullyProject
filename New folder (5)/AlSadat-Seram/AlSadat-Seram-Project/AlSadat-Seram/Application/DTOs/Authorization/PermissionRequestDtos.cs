using Domain.Entities.Approvals;
using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Authorization;

/// <summary>«اطلب الصلاحية» from the no-access page, screen 14 (contract M1 §2.6).</summary>
public sealed class CreatePermissionRequest
{
    [Required(ErrorMessage = "Common.Required")]
    [MaxLength(200, ErrorMessage = "Common.TooLong")]
    public string permissionCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Approval.ReasonRequired")]
    [MaxLength(ApprovalRequest.ReasonMaxLength, ErrorMessage = "Approval.ReasonRequired")]
    public string reason { get; set; } = string.Empty;
}

/// <summary>The request now waiting in the approvals center.</summary>
public sealed record PermissionRequestCreatedDto(int approvalRequestId);
