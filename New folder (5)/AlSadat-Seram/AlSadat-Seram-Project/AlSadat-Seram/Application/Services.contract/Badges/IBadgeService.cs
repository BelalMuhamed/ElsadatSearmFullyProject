using Application.DTOs.Users;
using Domain.Common;

namespace Application.Services.contract.Badges;

/// <summary>Every Sidebar and Topbar number in one call: <c>GET /api/me/badges</c>.</summary>
public interface IBadgeService
{
    /// <summary>
    /// The requests waiting for my decision (the same number as <c>GET /api/approvals/summary</c>),
    /// my unread notifications, and each registered group's number.
    /// </summary>
    Task<Result<MyBadgesDto>> GetAsync(CancellationToken cancellationToken = default);
}
