using Domain.Entities.Users;
using Domain.Enums;
using Infrastructure.Services.AuthServices;
using Microsoft.AspNetCore.Identity;
using Xunit;

namespace Application.UnitTests.Common;

/// <summary>Customers and plumbers have no email, and Identity must still save them (contract M5 §1.2).</summary>
public class OptionalEmailUserValidatorTests
{
    private const string TakenEmail = "taken@example.com";

    [Theory]
    [InlineData(UserType.Customer, null, null)]
    [InlineData(UserType.Plumber, null, null)]
    [InlineData(UserType.Employee, null, "InvalidEmail")]
    [InlineData(UserType.Employee, "free@example.com", null)]
    [InlineData(UserType.Customer, "01001234567", "InvalidEmail")]
    [InlineData(UserType.Customer, TakenEmail, "DuplicateEmail")]
    [InlineData(UserType.Employee, TakenEmail, "DuplicateEmail")]
    public async Task An_email_is_unique_when_set_and_required_for_staff_only(UserType type, string? email, string? error)
    {
        var result = await Validate(new ApplicationUser { UserType = type, Email = email });

        Assert.Equal(error, result.Errors.SingleOrDefault()?.Code);
    }

    [Fact]
    public async Task A_user_keeps_their_own_email()
        => Assert.True((await Validate(new ApplicationUser { Id = "owner", UserType = UserType.Employee, Email = TakenEmail })).Succeeded);

    private static async Task<IdentityResult> Validate(ApplicationUser user)
    {
        using var manager = new FakeUserManager();
        return await new OptionalEmailUserValidator(new IdentityErrorDescriber()).ValidateAsync(manager, user);
    }

    private sealed class FakeUserManager() : UserManager<ApplicationUser>(
        new NoStore(), null!, null!, [], [], null!, new IdentityErrorDescriber(), null!, null!)
    {
        public override Task<ApplicationUser?> FindByEmailAsync(string email)
            => Task.FromResult(email == TakenEmail ? new ApplicationUser { Id = "owner" } : null);
    }

    /// <summary>The manager insists on a store; the validator never reaches it.</summary>
    private sealed class NoStore : IUserStore<ApplicationUser>
    {
        public void Dispose() { }
        public Task<IdentityResult> CreateAsync(ApplicationUser user, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<IdentityResult> DeleteAsync(ApplicationUser user, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<ApplicationUser?> FindByIdAsync(string userId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<ApplicationUser?> FindByNameAsync(string normalizedUserName, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<string?> GetNormalizedUserNameAsync(ApplicationUser user, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<string> GetUserIdAsync(ApplicationUser user, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<string?> GetUserNameAsync(ApplicationUser user, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task SetNormalizedUserNameAsync(ApplicationUser user, string? normalizedName, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task SetUserNameAsync(ApplicationUser user, string? userName, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<IdentityResult> UpdateAsync(ApplicationUser user, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
