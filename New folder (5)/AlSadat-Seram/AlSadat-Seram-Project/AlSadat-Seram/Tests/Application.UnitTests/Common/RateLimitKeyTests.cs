using Infrastructure.Authorization;
using Microsoft.AspNetCore.Http;
using System.Net;
using System.Security.Claims;
using Xunit;

namespace Application.UnitTests.Common;

/// <summary>The global rate limit counts per signed-in user, per IP for everyone else (D86).</summary>
public class RateLimitKeyTests
{
    private static HttpContext Request(string? ip, ClaimsIdentity? identity = null)
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = ip is null ? null : IPAddress.Parse(ip);
        if (identity is not null)
            context.User = new ClaimsPrincipal(identity);
        return context;
    }

    private static ClaimsIdentity SignedIn(string claimType, string userId) => new([new Claim(claimType, userId)], "Bearer");

    [Theory]
    [InlineData(ClaimTypes.NameIdentifier)]
    [InlineData("sub")]
    public void A_signed_in_user_is_counted_alone_on_any_ip(string claimType)
    {
        var atOffice = RateLimitKey.For(Request("10.0.0.1", SignedIn(claimType, "mona")));
        var atHome = RateLimitKey.For(Request("41.0.0.9", SignedIn(claimType, "mona")));

        Assert.Equal("user:mona", atOffice);
        Assert.Equal(atOffice, atHome);
    }

    [Fact]
    public void Two_users_on_one_ip_do_not_share_a_limit()
        => Assert.NotEqual(
            RateLimitKey.For(Request("10.0.0.1", SignedIn("sub", "mona"))),
            RateLimitKey.For(Request("10.0.0.1", SignedIn("sub", "karim"))));

    [Fact]
    public void Anonymous_requests_are_counted_per_ip()
        => Assert.Equal("ip:10.0.0.1", RateLimitKey.For(Request("10.0.0.1")));

    [Fact]
    public void A_user_id_that_was_not_authenticated_is_not_trusted()
        => Assert.Equal("ip:10.0.0.1", RateLimitKey.For(Request("10.0.0.1", new ClaimsIdentity([new Claim("sub", "mona")]))));

    [Fact]
    public void A_request_without_an_ip_still_has_a_bucket()
        => Assert.Equal("ip:unknown", RateLimitKey.For(Request(null)));
}
