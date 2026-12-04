using Application.Common;
using Application.Services.contract.Authorization;
using Xunit;

namespace Application.UnitTests.Common;

/// <summary>Unit tests for <see cref="EffectivePermissionRules"/> and <see cref="UserAccess"/> — pure, no DB.</summary>
public class EffectivePermissionRulesTests
{
    private static readonly HashSet<int> Category = [1, 2, 3];
    private static readonly HashSet<int> Baseline = [9];

    [Fact]
    public void Effective_is_category_plus_grants_plus_baseline_minus_revokes()
        => Assert.Equal([1, 3, 5, 9], EffectivePermissionRules.Effective(Category, Baseline, [5], [2]).Order());

    [Fact]
    public void A_revoke_never_removes_a_baseline_permission()
        => Assert.Contains(9, EffectivePermissionRules.Effective(Category, Baseline, [], [9]));

    [Fact]
    public void Normalize_drops_a_grant_the_category_already_holds()
        => Assert.Equal([5], EffectivePermissionRules.Normalize(Category, Baseline, [1, 5, 9], []).Grants.Order());

    [Fact]
    public void Normalize_drops_a_revoke_of_something_the_category_lacks()
        => Assert.Equal([2], EffectivePermissionRules.Normalize(Category, Baseline, [], [2, 7, 9]).Revokes.Order());

    [Fact]
    public void Normalize_never_keeps_a_grant_and_a_revoke_of_the_same_permission()
    {
        var (grants, revokes) = EffectivePermissionRules.Normalize(new HashSet<int>(), Baseline, [4], [4]);
        Assert.Empty(grants.Intersect(revokes));
    }

    [Theory]
    [InlineData(9, PermissionSource.Baseline)]
    [InlineData(1, PermissionSource.Category)]
    [InlineData(2, PermissionSource.Revoked)]
    [InlineData(5, PermissionSource.Granted)]
    [InlineData(7, null)]
    public void SourceOf_tells_where_a_permission_comes_from(int permissionId, PermissionSource? expected)
        => Assert.Equal(expected, EffectivePermissionRules.SourceOf(
            permissionId, Category, Baseline, new HashSet<int> { 5 }, new HashSet<int> { 2 }));

    [Fact]
    public void A_super_admin_has_everything()
        => Assert.True(new UserAccess("s", IsActive: true, MustChangePassword: false, IsSuperAdmin: true, []).Has("Admin.Users.View"));

    [Fact]
    public void A_user_has_only_their_codes()
    {
        var access = new UserAccess("s", IsActive: true, MustChangePassword: false, IsSuperAdmin: false, ["Admin.Users.View"]);
        Assert.True(access.Has("Admin.Users.View"));
        Assert.False(access.Has("Admin.Users.Delete"));
    }

    [Fact]
    public void A_suspended_account_has_nothing_even_as_super_admin()
        => Assert.False(new UserAccess("s", IsActive: false, MustChangePassword: false, IsSuperAdmin: true, ["X"]).Has("X"));
}
