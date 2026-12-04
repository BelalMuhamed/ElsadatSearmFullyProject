namespace Application.Common;

/// <summary>Where a user's permission comes from on screen 11 (contract M1 §2.3).</summary>
public enum PermissionSource
{
    /// <summary>From the user's category.</summary>
    Category = 1,

    /// <summary>Added for this user (زيادة).</summary>
    Granted = 2,

    /// <summary>In the category but taken away from this user (مشالة); not effective.</summary>
    Revoked = 3,

    /// <summary>Held by everyone, locked.</summary>
    Baseline = 4
}

/// <summary>
/// The effective permissions in memory (contract M1 §1.4):
/// <c>(Category ∪ Grants ∪ Baseline) − Revokes</c>, a revoke never touching a baseline permission.
/// The same rule as <c>EffectivePermissionQueries</c> in SQL, for the screens and the tests.
/// </summary>
public static class EffectivePermissionRules
{
    /// <summary>The permission ids a user holds.</summary>
    public static HashSet<int> Effective(
        IReadOnlySet<int> category, IReadOnlySet<int> baseline,
        IEnumerable<int> grants, IEnumerable<int> revokes)
    {
        var effective = new HashSet<int>(category);
        effective.UnionWith(grants);
        effective.ExceptWith(revokes);
        effective.UnionWith(baseline);
        return effective;
    }

    /// <summary>
    /// Keeps only the rows that change something: a grant of what the category (or the baseline)
    /// lacks, a revoke of what the category has. So «+2 exceptions» on screen 10 stays right.
    /// </summary>
    public static (HashSet<int> Grants, HashSet<int> Revokes) Normalize(
        IReadOnlySet<int> category, IReadOnlySet<int> baseline,
        IEnumerable<int> grants, IEnumerable<int> revokes)
    {
        var keptGrants = grants.Where(id => !category.Contains(id) && !baseline.Contains(id)).ToHashSet();
        var keptRevokes = revokes.Where(id => category.Contains(id) && !baseline.Contains(id)).ToHashSet();
        keptGrants.ExceptWith(keptRevokes);
        return (keptGrants, keptRevokes);
    }

    /// <summary>Where one permission comes from for a user; null when they don't have it at all.</summary>
    public static PermissionSource? SourceOf(
        int permissionId, IReadOnlySet<int> category, IReadOnlySet<int> baseline,
        IReadOnlySet<int> grants, IReadOnlySet<int> revokes)
    {
        if (baseline.Contains(permissionId)) return PermissionSource.Baseline;
        if (revokes.Contains(permissionId)) return category.Contains(permissionId) ? PermissionSource.Revoked : null;
        if (category.Contains(permissionId)) return PermissionSource.Category;
        if (grants.Contains(permissionId)) return PermissionSource.Granted;
        return null;
    }
}
