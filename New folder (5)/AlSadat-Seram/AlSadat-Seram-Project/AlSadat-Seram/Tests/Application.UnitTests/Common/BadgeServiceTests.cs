using Application.DTOs.Approvals;
using Application.DTOs.Notifications;
using Application.Services.contract.Approvals;
using Application.Services.contract.Badges;
using Application.Services.contract.Notifications;
using Domain.Common;
using Infrastructure.Services.Badges;
using System.Reflection;
using Xunit;

namespace Application.UnitTests.Common;

/// <summary><c>GET /api/me/badges</c> (contract M1 §2.2): the Topbar numbers and the groups' sums.</summary>
public class BadgeServiceTests
{
    [Fact]
    public async Task Topbar_numbers_come_from_their_services()
    {
        var badges = await Service([]).GetAsync();

        Assert.True(badges.IsSuccess);
        Assert.Equal(6, badges.Data!.approvals);
        Assert.Equal(3, badges.Data.notifications);
        Assert.Empty(badges.Data.groups);
    }

    [Fact]
    public async Task Providers_of_one_group_add_up_and_each_group_is_its_own()
    {
        var badges = await Service([new Provider("plumbers", 5), new Provider("plumbers", 2), new Provider("sales", 3), new Provider("reps", 0)]).GetAsync();

        Assert.Equal(new Dictionary<string, int> { ["plumbers"] = 7, ["sales"] = 3, ["reps"] = 0 }, badges.Data!.groups);
    }

    private static BadgeService Service(IEnumerable<IBadgeProvider> providers) => new(
        Stub<IApprovalService>.With(nameof(IApprovalService.GetSummaryAsync),
            Task.FromResult(Result<ApprovalSummaryDto>.Success(new ApprovalSummaryDto(6, 1, [])))),
        Stub<INotificationService>.With(nameof(INotificationService.GetUnreadCountAsync),
            Task.FromResult(Result<UnreadCountDto>.Success(new UnreadCountDto(3)))),
        providers);

    private sealed record Provider(string Group, int Count) : IBadgeProvider
    {
        public Task<int> CountAsync(CancellationToken cancellationToken) => Task.FromResult(Count);
    }

    /// <summary>An interface whose one method answers a fixed value; any other call fails the test.</summary>
    public class Stub<T> : DispatchProxy where T : class
    {
        private string _method = string.Empty;
        private object? _answer;

        public static T With(string method, object answer)
        {
            var proxy = Create<T, Stub<T>>();
            var stub = (Stub<T>)(object)proxy;
            stub._method = method;
            stub._answer = answer;
            return proxy;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
            => targetMethod?.Name == _method ? _answer : throw new InvalidOperationException($"Unexpected call: {targetMethod?.Name}");
    }
}
