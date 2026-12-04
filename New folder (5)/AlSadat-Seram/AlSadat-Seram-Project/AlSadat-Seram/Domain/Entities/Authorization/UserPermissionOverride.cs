using Domain.Entities.Users;
using Domain.Enums;

namespace Domain.Entities.Authorization;

/// <summary>
/// One cell of a user's permissions that differs from their category (contract M1 §1.4): a grant
/// of something the category lacks, or a revoke of something it has. PK (<see cref="UserId"/>,
/// <see cref="PermissionId"/>). A row that no longer changes anything (a grant the category now
/// holds, a revoke of something it lacks) is deleted when saving, so the «+2» count stays right.
/// Not audited row by row: each save is one <c>IAuditTrail</c> event in <c>AuditAreas.UserPermissions</c>
/// (the history on screen 11).
/// </summary>
public class UserPermissionOverride
{
    public string UserId { get; set; } = string.Empty;
    public virtual ApplicationUser User { get; set; } = null!;

    public int PermissionId { get; set; }
    public virtual Permission Permission { get; set; } = null!;

    public PermissionOverrideKind Kind { get; set; }

    /// <summary>The approved permission request this grant came from, if any.</summary>
    public int? ApprovalRequestId { get; set; }

    /// <summary><c>ApplicationUser.Id</c> of who made the change, from the token; null when the
    /// system made it (a migration).</summary>
    public string? ChangedBy { get; set; }

    /// <summary>UTC.</summary>
    public DateTime ChangedAt { get; set; }
}
