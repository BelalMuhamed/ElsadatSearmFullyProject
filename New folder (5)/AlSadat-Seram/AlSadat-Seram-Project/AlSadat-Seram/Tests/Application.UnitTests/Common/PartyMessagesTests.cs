using Application.DTOs.Parties;
using Domain.Enums;
using Infrastructure.Services.LocalizationServices;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Application.UnitTests.Common;

/// <summary>Keys the customers and suppliers code builds from a name; a missing one would reach the user as a key.</summary>
public class PartyMessagesTests
{
    public static TheoryData<string> Keys =>
    [
        .. CustomerExportColumns.All.Select(c => $"Customers.Column.{c}"),
        .. SupplierExportColumns.All.Select(c => $"Suppliers.Column.{c}"),
        .. PlumberExportColumns.All.Select(c => $"Plumbers.Column.{c}"),
        .. Enum.GetNames<CustomerType>().SelectMany(t => new[] { $"CustomerType.{t}", $"Audit.Value.CustomerType.{t}" }),
        .. Enum.GetNames<CustomerBalanceFilter>().Select(b => $"Customers.Balance.{b}"),
        .. Enum.GetNames<SupplierBalanceFilter>().Select(b => $"Suppliers.Balance.{b}"),
        .. Enum.GetNames<JournalSourceType>().Select(s => $"Journal.Source.{s}"),
        .. Enum.GetNames<LoyaltyReason>().Select(r => $"LoyaltyReason.{r}"),
        .. Enum.GetNames<UserStatus>().Select(s => $"UserStatus.{s}")
    ];

    [Theory]
    [MemberData(nameof(Keys))]
    public void Every_built_key_has_a_text(string key)
        => Assert.All(new LocalizationService(new HttpContextAccessor()).AllTexts(key), text => Assert.NotEqual(key, text));
}
