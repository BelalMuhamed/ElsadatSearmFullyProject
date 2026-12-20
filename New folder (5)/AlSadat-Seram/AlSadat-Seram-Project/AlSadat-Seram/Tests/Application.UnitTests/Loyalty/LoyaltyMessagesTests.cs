using Domain.Enums;
using Infrastructure.Services.LocalizationServices;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Application.UnitTests.Loyalty;

/// <summary>Keys built from the points enums; a missing one would reach the user as a key.</summary>
public class LoyaltyMessagesTests
{
    public static TheoryData<string> Keys =>
    [
        .. Enum.GetNames<LoyaltyReason>().Select(r => $"LoyaltyReason.{r}"),
        .. Enum.GetNames<LoyaltyEntryStatus>().Select(s => $"LoyaltyStatus.{s}")
    ];

    [Theory]
    [MemberData(nameof(Keys))]
    public void Every_built_key_has_a_text(string key)
        => Assert.All(new LocalizationService(new HttpContextAccessor()).AllTexts(key), text => Assert.NotEqual(key, text));
}
