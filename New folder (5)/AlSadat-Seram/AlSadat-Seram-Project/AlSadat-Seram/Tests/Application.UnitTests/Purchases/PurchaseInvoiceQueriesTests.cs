using Application.DTOs.Purchases;
using Infrastructure.Data;
using Infrastructure.Services.LocalizationServices;
using Infrastructure.Services.Purchases;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Application.UnitTests.Purchases;

/// <summary>Every list query must become SQL: EF throws while translating, so no database is needed.</summary>
public class PurchaseInvoiceQueriesTests
{
    private static AppDbContext Context() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseSqlServer("Server=unused.invalid;Database=none;Connect Timeout=1").Options);

    [Theory]
    [InlineData(null)]
    [InlineData(PurchaseInvoiceStatusFilter.Draft)]
    [InlineData(PurchaseInvoiceStatusFilter.Confirmed)]
    [InlineData(PurchaseInvoiceStatusFilter.CancelPending)]
    [InlineData(PurchaseInvoiceStatusFilter.Cancelled)]
    public void The_list_is_one_query_whatever_the_filters(PurchaseInvoiceStatusFilter? status)
    {
        using var context = Context();
        var filters = new PurchaseInvoiceFilters("SH", status, 1, 2, new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31));

        var sql = PurchaseInvoiceQueries.Rows(context, PurchaseInvoiceQueries.Filtered(context, filters)).Skip(0).Take(20).ToQueryString();

        // A draft without the supplier's date sorts by its day in Egypt, not in UTC.
        Assert.Contains("AT TIME ZONE", sql);
        Assert.Contains("ORDER BY", sql);
    }

    [Fact]
    public void Last_prices_are_one_query()
    {
        using var context = Context();
        Assert.Contains("[PurchaseInvoiceLines]", PurchaseInvoiceQueries.LastPrices(context, [1, 2]).ToQueryString());
    }

    public static TheoryData<string> Keys =>
    [
        .. PurchaseInvoiceExportColumns.All.Select(c => $"Purchases.Column.{c}"),
        .. Enum.GetNames<PurchaseInvoiceStatusFilter>().Select(s => $"Purchases.Status.{s}"),
        "Audit.Area.Purchases", "Supplier.Inactive", "Purchase.InvalidQuantity", "Purchase.InvalidMoney", "Purchase.TotalTooBig"
    ];

    [Theory]
    [MemberData(nameof(Keys))]
    public void Every_built_key_has_a_text(string key)
        => Assert.All(new LocalizationService(new HttpContextAccessor()).AllTexts(key), text => Assert.NotEqual(key, text));
}
