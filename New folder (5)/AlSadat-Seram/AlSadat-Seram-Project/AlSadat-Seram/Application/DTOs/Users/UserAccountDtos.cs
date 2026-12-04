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

/// <summary>
/// <c>POST /api/auth/forgot-password</c>: the phone, username or email the user signs in with. The
/// answer is the same whether the account exists or not.
/// </summary>
public sealed class ForgotPasswordRequest
{
    /// <summary>Longest identifier (an email).</summary>
    public const int IdentifierMaxLength = 256;

    [Required(ErrorMessage = "Common.Required")]
    [StringLength(IdentifierMaxLength, ErrorMessage = "Common.TooLong")]
    public string identifier { get; set; } = string.Empty;
}

/// <summary>The temporary password, shown once (D66); never logged or stored in clear.</summary>
public sealed record TemporaryPasswordDto(string temporaryPassword);
