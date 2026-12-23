using Domain.Common;
using Domain.Entities;
using Domain.Entities.Users;
using Domain.Enums;
using Infrastructure.Services.Parties;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Application.UnitTests.Common;

/// <summary>A plumber and their login stay equal from both sides (contract M5 §1.4).</summary>
public class PlumberAccountSyncTests
{
    private const string Phone = "01001234567";

    private static readonly UserManager<ApplicationUser> Users = new(
        new NoStore(), Options.Create(new IdentityOptions()), new PasswordHasher<ApplicationUser>(), [], [],
        new UpperInvariantLookupNormalizer(), new IdentityErrorDescriber(), null!, NullLogger<UserManager<ApplicationUser>>.Instance);

    private static ApplicationUser NewLogin() => PhoneLogins.New(
        Users, UserType.Plumber, SeedPermissionCategory.Plumber, "محمود السباك", Phone, cityId: 3, "ش الجيش");

    private static bool HasPassword(ApplicationUser user, string password)
        => Users.PasswordHasher.VerifyHashedPassword(user, user.PasswordHash!, password) != PasswordVerificationResult.Failed;

    [Fact]
    public void A_new_login_is_the_phone_with_the_first_password_and_no_email()
    {
        var user = NewLogin();

        Assert.Equal((Phone, Phone, Phone), (user.UserName, user.NormalizedUserName, user.PhoneNumber));
        Assert.Null(user.Email);
        Assert.True(user.MustChangePassword);
        Assert.Equal((int)SeedPermissionCategory.Plumber, user.PermissionCategoryId);
        Assert.True(HasPassword(user, InitialPasswordPolicy.Build(Phone, "محمود السباك")));
    }

    [Theory]
    [InlineData(UserStatus.Active, true)]
    [InlineData(UserStatus.Suspended, false)]
    public void The_account_is_copied_onto_the_plumber(UserStatus status, bool isActive)
    {
        var user = NewLogin();
        user.Status = status;
        var plumber = new Plumber { Name = "قديم", Phone = "01111111111", IsActive = !isActive };

        PlumberAccountSync.Copy(user, plumber);

        Assert.Equal((user.FullName, Phone, 3, "ش الجيش", isActive),
            (plumber.Name, plumber.Phone, plumber.CityId, plumber.Address, plumber.IsActive));
    }

    [Fact]
    public async Task The_plumber_is_copied_onto_the_account_and_an_unused_first_password_follows_the_name()
    {
        var user = NewLogin();
        var plumber = new Plumber { Name = "أحمد السباك", Phone = Phone, CityId = null, Address = null, User = user };

        // The same phone, so no session is ended and the database isn't needed.
        await PlumberAccountSync.ToAccountAsync(context: null!, Users, plumber, DateTime.UtcNow, ipAddress: null, CancellationToken.None);

        Assert.Equal(("أحمد السباك", (int?)null, (string?)null), (user.FullName, user.CityID, user.Address));
        Assert.True(HasPassword(user, InitialPasswordPolicy.Build(Phone, "أحمد السباك")));
    }

    [Fact]
    public async Task A_password_of_their_own_stays()
    {
        var user = NewLogin();
        user.PasswordHash = Users.PasswordHasher.HashPassword(user, "mine123");
        var plumber = new Plumber { Name = "أحمد", Phone = Phone, User = user };

        await PlumberAccountSync.ToAccountAsync(context: null!, Users, plumber, DateTime.UtcNow, ipAddress: null, CancellationToken.None);

        Assert.True(HasPassword(user, "mine123"));
    }

    [Fact]
    public async Task A_plumber_without_a_login_changes_nothing_else()
        => await PlumberAccountSync.ToAccountAsync(
            context: null!, Users, new Plumber { Name = "أحمد", Phone = Phone }, DateTime.UtcNow, ipAddress: null, CancellationToken.None);

    [Theory]
    [InlineData(null, true, false, null)]
    [InlineData(null, true, true, "Plumber.PhoneHasAccount")]
    [InlineData(null, false, false, "Plumber.Inactive")]
    [InlineData("u-1", true, true, "Plumber.HasAccount")]
    public void A_login_is_refused_for_the_same_reasons_one_by_one_or_together(string? userId, bool isActive, bool phoneIsUsed, string? refusal)
        => Assert.Equal(refusal, PlumberService.AccountRefusal(
            new Plumber { Name = "أحمد", Phone = Phone, UserId = userId, IsActive = isActive }, phoneIsUsed));

    /// <summary>The manager needs a store; these tests only hash and normalize.</summary>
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
