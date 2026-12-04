namespace Application.Services.contract.Badges;

/// <summary>
/// One Sidebar group's number for the signed-in user (contract M1 §2.2), e.g. «المبيعات ٣». A module
/// registers one provider per group it counts; the number is one <c>COUNT</c> query. M1 has none: the
/// «الإدارة» group shows no number on the Sidebar mockup.
/// </summary>
public interface IBadgeProvider
{
    /// <summary>The group's first URL segment, as the frontend's Sidebar names it (e.g. <c>sales</c>).</summary>
    string Group { get; }

    /// <summary>The number for the signed-in user; 0 hides the badge.</summary>
    Task<int> CountAsync(CancellationToken cancellationToken);
}
