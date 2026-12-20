using Domain.Entities;
using Domain.Entities.Users;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Parties;

/// <summary>
/// Keeps a plumber and their login equal (contract M5 §1.4): the name, phone, city, address and status are on
/// both rows. Every place that changes either side calls this before its save, so both change in one
/// transaction: the plumbers screen, <c>PUT /api/me</c>, and suspending from the users screen.
/// </summary>
internal static class PlumberAccountSync
{
    /// <summary>Copies the account onto its plumber; does nothing for any other account.</summary>
    public static async Task ToPlumberAsync(AppDbContext context, ApplicationUser user, CancellationToken cancellationToken)
    {
        if (user.UserType != UserType.Plumber)
            return;
        if (await context.Plumbers.FirstOrDefaultAsync(p => p.UserId == user.Id, cancellationToken) is { } plumber)
            Copy(user, plumber);
    }

    /// <summary>Copies the plumber's details (not their status) onto their account, with what a new phone does to it.</summary>
    public static Task ToAccountAsync(
        AppDbContext context, UserManager<ApplicationUser> userManager, Plumber plumber, DateTime nowUtc, string? ipAddress, CancellationToken cancellationToken)
        => plumber.User is { } user
            ? PhoneLogins.ChangeAsync(
                context, userManager, user, plumber.Name, plumber.Phone, plumber.CityId, plumber.Address, nowUtc, ipAddress, cancellationToken)
            : Task.CompletedTask;

    /// <summary>The fields both rows have.</summary>
    internal static void Copy(ApplicationUser user, Plumber plumber)
    {
        plumber.Name = user.FullName;
        plumber.Phone = user.PhoneNumber!;
        plumber.CityId = user.CityID;
        plumber.Address = user.Address;
        plumber.IsActive = user.Status == UserStatus.Active && !user.IsDeleted;
    }
}
