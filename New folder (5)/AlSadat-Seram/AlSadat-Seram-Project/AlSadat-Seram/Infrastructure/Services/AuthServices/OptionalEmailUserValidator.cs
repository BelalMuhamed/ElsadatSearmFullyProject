using Domain.Entities.Users;
using Domain.Enums;
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace Infrastructure.Services.AuthServices;

/// <summary>
/// Identity's <c>RequireUniqueEmail</c> refuses every save of a user without an email, a failed or successful
/// sign-in included. Customers and plumbers sign in with their phone and have none (contract M5 §1.2), so this
/// replaces it: required for everyone else, unique and well-formed whenever it is set.
/// </summary>
public sealed class OptionalEmailUserValidator(IdentityErrorDescriber describer) : IUserValidator<ApplicationUser>
{
    private static readonly EmailAddressAttribute EmailRule = new();

    /// <summary>True when an account of this type may have no email.</summary>
    public static bool IsEmailOptional(UserType type) => type is UserType.Customer or UserType.Plumber;

    /// <inheritdoc />
    public async Task<IdentityResult> ValidateAsync(UserManager<ApplicationUser> manager, ApplicationUser user)
    {
        if (string.IsNullOrWhiteSpace(user.Email))
            return IsEmailOptional(user.UserType) ? IdentityResult.Success : IdentityResult.Failed(describer.InvalidEmail(user.Email));
        if (!EmailRule.IsValid(user.Email))
            return IdentityResult.Failed(describer.InvalidEmail(user.Email));

        var owner = await manager.FindByEmailAsync(user.Email);
        return owner is null || owner.Id == user.Id
            ? IdentityResult.Success
            : IdentityResult.Failed(describer.DuplicateEmail(user.Email));
    }
}
