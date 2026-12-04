using Application.Services.contract.Authorization;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace Infrastructure.Services.Authorization;

/// <inheritdoc />
public sealed class UserAccessService(AppDbContext context, HybridCache cache) : IUserAccessService
{
    /// <summary>How long an entry lives in each cache level (D3's safety net).</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

    private static readonly HybridCacheEntryOptions EntryOptions = new()
    {
        Expiration = Lifetime,
        LocalCacheExpiration = Lifetime
    };

    /// <summary>The cache key of a user's access.</summary>
    public static string KeyOf(string userId) => $"perm:{userId}";

    /// <inheritdoc />
    public async Task<UserAccess?> GetAsync(string userId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        return await cache.GetOrCreateAsync(
            KeyOf(userId),
            (context, userId),
            static (state, ct) => new ValueTask<UserAccess?>(ReadAsync(state.context, state.userId, ct)),
            EntryOptions,
            cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async Task InvalidateAsync(IEnumerable<string> userIds, CancellationToken cancellationToken = default)
    {
        var keys = userIds.Distinct().Select(KeyOf).ToList();
        if (keys.Count > 0)
            await cache.RemoveAsync(keys, cancellationToken);
    }

    private static async Task<UserAccess?> ReadAsync(AppDbContext context, string userId, CancellationToken ct)
    {
        var user = await context.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new
            {
                u.SecurityStamp,
                IsActive = !u.IsDeleted && u.Status == UserStatus.Active,
                u.MustChangePassword,
                u.IsSuperAdmin,
                u.PermissionCategoryId
            })
            .FirstOrDefaultAsync(ct);

        if (user is null)
            return null;

        var permissions = user.IsActive && !user.IsSuperAdmin
            ? await EffectivePermissionQueries.CodesOf(context, userId, user.PermissionCategoryId).ToArrayAsync(ct)
            : [];

        return new UserAccess(
            user.SecurityStamp ?? string.Empty, user.IsActive, user.MustChangePassword, user.IsSuperAdmin, permissions);
    }
}
