using Domain.Common;
using Domain.Entities.Users;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Services.AuthServices;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Parties;

/// <summary>
/// The accounts of people who sign in with their phone: customers and plumbers (contract M5 §1.2, §1.4).
/// One place for the first password (D17) and for what a new phone or name does to it.
/// </summary>
internal static class PhoneLogins
{
    /// <summary>A new account, not added to the context: the phone is the login, no email, first password of D17.</summary>
    public static ApplicationUser New(
        UserManager<ApplicationUser> userManager, UserType type, SeedPermissionCategory category, string name, string phone, int? cityId, string? address)
    {
        var user = new ApplicationUser
        {
            FullName = name,
            Address = address,
            CityID = cityId,
            UserType = type,
            PermissionCategoryId = (int)category,
            MustChangePassword = true,
            LockoutEnabled = true
        };
        SetPhone(userManager, user, phone);
        user.PasswordHash = userManager.PasswordHasher.HashPassword(user, InitialPasswordPolicy.Build(phone, name));
        return user;
    }

    /// <summary>
    /// Changes the account's details; the caller saves. A new phone is the new login id and ends every
    /// session. Someone who never signed in and still has the first password gets it built again from the
    /// corrected phone or name, or nobody would know why they can't get in; a temporary password stays.
    /// </summary>
    /// <returns>Whether the phone changed.</returns>
    public static async Task<bool> ChangeAsync(
        AppDbContext context, UserManager<ApplicationUser> userManager, ApplicationUser user,
        string name, string phone, int? cityId, string? address, DateTime nowUtc, string? ipAddress, CancellationToken cancellationToken)
    {
        var phoneChanged = user.PhoneNumber != phone;
        var firstPassword = InitialPasswordPolicy.Build(phone, name);
        var oldFirstPassword = InitialPasswordPolicy.Build(user.PhoneNumber!, user.FullName);
        var rebuildPassword = user.LastLoginAt is null && firstPassword != oldFirstPassword && user.PasswordHash is { } hash
            && userManager.PasswordHasher.VerifyHashedPassword(user, hash, oldFirstPassword) != PasswordVerificationResult.Failed;

        user.FullName = name;
        user.CityID = cityId;
        user.Address = address;
        if (phoneChanged)
        {
            SetPhone(userManager, user, phone);
            await UserSessions.EndAllAsync(context, user, RevokedReason.LoginIdChanged, nowUtc, ipAddress, cancellationToken);
        }
        if (rebuildPassword)
            user.PasswordHash = userManager.PasswordHasher.HashPassword(user, firstPassword);
        return phoneChanged;
    }

    /// <summary>The accounts, other than <paramref name="exceptUserId"/>, using the number as phone or username.</summary>
    public static IQueryable<ApplicationUser> Owners(AppDbContext context, string phone, string? exceptUserId)
        => context.Users
            .AsNoTracking()
            .Where(u => u.Id != exceptUserId && (u.PhoneNumber == phone || u.NormalizedUserName == phone));

    /// <summary>
    /// Which of the numbers an account already uses as phone or username: <see cref="Owners"/> for many at once.
    /// Two lookups, each on its own index; one query with both conditions scans the table.
    /// </summary>
    public static async Task<HashSet<string>> UsedAsync(AppDbContext context, IReadOnlyCollection<string> phones, CancellationToken cancellationToken)
    {
        var used = await context.Users.AsNoTracking()
            .Where(u => phones.Contains(u.PhoneNumber!)).Select(u => u.PhoneNumber!).ToListAsync(cancellationToken);
        var userNames = await context.Users.AsNoTracking()
            .Where(u => phones.Contains(u.NormalizedUserName!)).Select(u => u.NormalizedUserName!).ToListAsync(cancellationToken);
        return [.. used, .. userNames];
    }

    /// <summary>The phone is also the login id (D17).</summary>
    private static void SetPhone(UserManager<ApplicationUser> userManager, ApplicationUser user, string phone)
    {
        user.PhoneNumber = phone;
        user.UserName = phone;
        user.NormalizedUserName = userManager.NormalizeName(phone);
    }
}
