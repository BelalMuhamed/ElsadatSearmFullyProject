using Application.DTOs.Purchases;
using Domain.Entities.Numbering;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Printing;
using Infrastructure.Services.LocalizationServices;
using Infrastructure.Services.Purchases;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Application.UnitTests.Purchases;

/// <summary>The queries must become SQL (EF throws while translating, so no database is needed), and every built key needs its text.</summary>
public class PurchaseReturnQueriesTests
{
    private static AppDbContext Context() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseSqlServer("Server=unused.invalid;Database=none;Connect Timeout=1").Options);

    [Theory]
    [InlineData(null)]
    [InlineData(PurchaseReturnStatusFilter.Draft)]
    [InlineData(PurchaseReturnStatusFilter.Confirmed)]
    [InlineData(PurchaseReturnStatusFilter.CancelPending)]
    [InlineData(PurchaseReturnStatusFilter.Cancelled)]
    public void The_list_is_one_query_whatever_the_filters(PurchaseReturnStatusFilter? status)
    {
        using var context = Context();
        var filters = new PurchaseReturnFilters("RET", status, 1, 2, new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31));

        var sql = PurchaseReturnQueries.Rows(context, PurchaseReturnQueries.Filtered(context, filters)).Skip(0).Take(20).ToQueryString();

        Assert.Contains("AT TIME ZONE", sql);
        Assert.Contains("ORDER BY", sql);
    }

    [Fact]
    public void Top_products_are_one_query()
    {
        using var context = Context();
        Assert.Contains("[PurchaseReturnLines]", SupplierPurchasesService.TopProducts(context, 1).ToQueryString());
    }

    [Fact]
    public void Purchase_returns_are_numbered_apart_from_sales_returns()
    {
        Assert.Equal("RET-P", DocumentSequence.Defaults.Single(s => s.DocumentType == DocumentType.PurchaseReturn).Prefix);
        Assert.Equal(DocumentSequence.Defaults.Count, DocumentSequence.Defaults.Select(s => s.Prefix).Distinct().Count());
    }

    public static TheoryData<string> Keys =>
    [
        .. PurchaseReturnExportColumns.All.Select(c => $"PurchaseReturns.Column.{c}"),
        .. Enum.GetNames<PurchaseReturnStatusFilter>().Select(s => $"PurchaseReturns.Status.{s}"),
        .. Enum.GetValues<PrintTemplate>().Select(DocumentPrinter.TitleKey),
        .. new[]
        {
            "Supplier", "Phone", "Date", "SupplierNumber", "Warehouse", "ConfirmedBy", "Invoice", "Reason", "Note", "Code", "Product", "Quantity",
            "UnitPrice", "NetPrice", "LineDiscount", "Amount", "LinesTotal", "Discount", "Net", "Vat", "VatRate", "Total", "TotalQuantity",
            "DeliveredBy", "ReceivedBy"
        }.Select(name => $"Purchases.Print.{name}"),
        "ApprovalType.PurchaseReturnCancel", "Purchase.HasReturns", "Purchases.Filter.Warehouse",
        "PurchaseReturn.NotFound", "PurchaseReturn.NotDraft", "PurchaseReturn.NotConfirmed", "PurchaseReturn.NoLines", "PurchaseReturn.ReasonRequired",
        "PurchaseReturn.TooMuch", "PurchaseReturn.CancelPending", "PurchaseReturn.NothingLeft", "PurchaseReturn.NoStock"
    ];

    [Theory]
    [MemberData(nameof(Keys))]
    public void Every_built_key_has_a_text(string key)
        => Assert.All(new LocalizationService(new HttpContextAccessor()).AllTexts(key), text => Assert.NotEqual(key, text));
}
