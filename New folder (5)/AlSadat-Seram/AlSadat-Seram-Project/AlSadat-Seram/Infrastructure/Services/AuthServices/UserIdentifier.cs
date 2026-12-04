using Domain.Entities.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.AuthServices;

/// <summary>
/// What a user signs in with (contract M1 §2.1): phone, then username, then email — the first match
/// wins. Shared by the login and «نسيت كلمة السر» so both read the identifier the same way.
/// </summary>
internal static class UserIdentifier
{
    /// <summary>The user behind <paramref name="identifier"/>, deleted or suspended ones included; null when none.</summary>
    public static async Task<ApplicationUser?> FindAsync(UserManager<ApplicationUser> users, string identifier)
    {
        var byPhone = await users.Users.FirstOrDefaultAsync(u => u.PhoneNumber == identifier);
        if (byPhone != null) return byPhone;

        var byUserName = await users.FindByNameAsync(identifier);
        if (byUserName != null) return byUserName;

        return await users.FindByEmailAsync(identifier);
    }
}
