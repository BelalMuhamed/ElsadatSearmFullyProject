using Domain.Entities.Users;
using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Users;

/// <summary>
/// <c>POST /api/users/{id}/suspend</c>: why. An empty reason is 400 <c>User.SuspendReasonRequired</c>
/// (checked in the service so the screen gets that message, not the general «required»).
/// </summary>
public sealed class SuspendUserRequest
{
    [StringLength(ApplicationUser.SuspendedReasonMaxLength, ErrorMessage = "Common.TooLong")]
    public string? reason { get; set; }
}
