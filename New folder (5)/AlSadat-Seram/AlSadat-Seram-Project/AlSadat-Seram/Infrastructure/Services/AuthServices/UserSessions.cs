using Domain.Entities.Users;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.AuthServices;

/// <summary>
/// Ends every session of a user (D3): revokes their live refresh tokens and gives them a new security
/// stamp, so every access token stops at its next request. Nothing is saved: it goes with the caller's
/// save, and the commit forgets the user's cached access (<c>UserAccessInvalidationInterceptor</c>).
/// </summary>
internal static class UserSessions
{
    /// <summary>Returns how many refresh tokens were revoked.</summary>
    public static async Task<int> EndAllAsync(
        AppDbContext context, ApplicationUser user, RevokedReason reason, DateTime nowUtc, string? ipAddress, CancellationToken cancellationToken)
    {
        var tokens = await context.RefreshTokens
            .Where(t => t.UserId == user.Id && t.RevokedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var token in tokens)
        {
            token.RevokedAt = nowUtc;
            token.RevokedByIp = ipAddress;
            token.RevokedReason = reason;
        }
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        user.ConcurrencyStamp = Guid.NewGuid().ToString();
        return tokens.Count;
    }
}
