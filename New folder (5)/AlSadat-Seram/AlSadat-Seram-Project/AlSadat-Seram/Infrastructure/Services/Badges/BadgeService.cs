using Application.DTOs.Users;
using Application.Services.contract.Approvals;
using Application.Services.contract.Badges;
using Application.Services.contract.Notifications;
using Domain.Common;

namespace Infrastructure.Services.Badges;

/// <inheritdoc cref="IBadgeService" />
/// <remarks>
/// The counts run one after the other: they share the request's <c>DbContext</c>. The approvals and
/// unread numbers come from their own services, so the Topbar and its pages always agree.
/// </remarks>
public sealed class BadgeService(
    IApprovalService approvals,
    INotificationService notifications,
    IEnumerable<IBadgeProvider> providers) : IBadgeService
{
    /// <inheritdoc />
    public async Task<Result<MyBadgesDto>> GetAsync(CancellationToken cancellationToken = default)
    {
        var waiting = await approvals.GetSummaryAsync(cancellationToken);
        var unread = await notifications.GetUnreadCountAsync(cancellationToken);

        var groups = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var provider in providers)
            groups[provider.Group] = groups.GetValueOrDefault(provider.Group) + await provider.CountAsync(cancellationToken);

        return Result<MyBadgesDto>.Success(new MyBadgesDto(waiting.Data?.Total ?? 0, unread.Data?.Count ?? 0, groups));
    }
}
