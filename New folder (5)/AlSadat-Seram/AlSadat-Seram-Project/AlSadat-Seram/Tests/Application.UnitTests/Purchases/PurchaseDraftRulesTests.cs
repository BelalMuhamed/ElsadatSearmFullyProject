using Application.Common;
using Application.DTOs.Purchases;
using Domain.Enums;
using System.Text.Json;
using Xunit;

namespace Application.UnitTests.Purchases;

/// <summary>What a purchase draft is refused for (contract M6 §1.3, §1.4) — pure, no DB.</summary>
public class PurchaseDraftRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 23);

    private static SavePurchaseInvoiceRequest Draft(params PurchaseLineRequest[] lines) => new()
    {
        SupplierId = 1, VatRate = 14, Lines = lines.Length > 0 ? [.. lines] : [Line(10, 100)]
    };

    private static PurchaseLineRequest Line(double? quantity, double? price, DiscountType? type = null, double? value = null) => new()
    {
        ProductId = 1, Quantity = (decimal?)quantity, UnitPrice = (decimal?)price, DiscountType = type, DiscountValue = (decimal?)value
    };

    private static void AssertOnly(string field, string key, SavePurchaseInvoiceRequest draft)
    {
        var error = Assert.Single(PurchaseDraftRules.Errors(draft, Today)!);
        Assert.Equal((field, key), (error.Key, Assert.Single(error.Value)));
    }

    [Fact]
    public void A_good_draft_passes()
    {
        var draft = Draft(Line(2.125, 0), Line(1, 9.99, DiscountType.Percent, 100), Line(1, 5, DiscountType.Amount, 5));
        draft.SupplierInvoiceDate = Today;
        Assert.Null(PurchaseDraftRules.Errors(draft, Today));
    }

    /// <summary>The screen sends the discount type by its name, on a line and on the invoice (contract M6 §2.2).</summary>
    [Theory]
    [InlineData("Percent", DiscountType.Percent)]
    [InlineData("Amount", DiscountType.Amount)]
    public void The_discount_type_is_read_by_its_name(string sent, DiscountType expected)
    {
        var json = $$"""
            { "supplierId": 1, "vatRate": 14, "discountType": "{{sent}}", "discountValue": 5, "rowVersion": "AAAAAAAAB9E=",
              "lines": [{ "productId": 1, "quantity": 2, "unitPrice": 100, "discountType": "{{sent}}", "discountValue": 10 }] }
            """;

        SavePurchaseInvoiceRequest[] drafts =
        [
            JsonSerializer.Deserialize<SavePurchaseInvoiceRequest>(json, JsonSerializerOptions.Web)!,
            JsonSerializer.Deserialize<UpdatePurchaseInvoiceRequest>(json, JsonSerializerOptions.Web)!
        ];

        Assert.All(drafts, draft =>
        {
            Assert.Equal((expected, 5m), (draft.DiscountType, draft.DiscountValue));
            var line = Assert.Single(draft.Lines);
            Assert.Equal((expected, 10m), (line.DiscountType, line.DiscountValue));
            Assert.Null(PurchaseDraftRules.Errors(draft, Today));
        });
    }

    [Theory]
    [InlineData(0d)]
    [InlineData(-1d)]
    [InlineData(1.0001)]
    [InlineData(null)]
    public void Wrong_quantity(double? quantity)
        => AssertOnly("lines[1].quantity", PurchaseDraftRules.InvalidQuantity, Draft(Line(1, 1), Line(quantity, 1)));

    [Theory]
    [InlineData(-0.01)]
    [InlineData(1.005)]
    [InlineData(10_000_000d)]
    [InlineData(null)]
    public void Wrong_price(double? price)
        => AssertOnly("lines[0].unitPrice", PurchaseDraftRules.InvalidMoney, Draft(Line(1, price)));

    [Theory]
    [InlineData(DiscountType.Percent, 101d, PurchaseDraftRules.DiscountTooBig)]
    [InlineData(DiscountType.Amount, 1000.01, PurchaseDraftRules.DiscountTooBig)]
    [InlineData(DiscountType.Amount, -1d, PurchaseDraftRules.InvalidMoney)]
    [InlineData(DiscountType.Percent, null, "Common.Required")]
    [InlineData(null, 5d, "Common.Required")]
    public void Wrong_discount_on_a_line_or_on_the_invoice(DiscountType? type, double? value, string key)
    {
        AssertOnly("lines[0].discountValue", key, Draft(Line(10, 100, type, value)));

        var draft = Draft();
        (draft.DiscountType, draft.DiscountValue) = (type, (decimal?)value);
        AssertOnly("discountValue", key, draft);
    }

    [Fact]
    public void The_invoice_discount_is_taken_after_the_line_discounts()
    {
        var draft = Draft(Line(10, 100, DiscountType.Amount, 900));
        (draft.DiscountType, draft.DiscountValue) = (DiscountType.Amount, 101);
        AssertOnly("discountValue", PurchaseDraftRules.DiscountTooBig, draft);
    }

    [Fact]
    public void A_future_supplier_date_or_a_wrong_vat_rate()
    {
        var draft = Draft();
        draft.SupplierInvoiceDate = Today.AddDays(1);
        AssertOnly("supplierInvoiceDate", PurchaseDraftRules.FutureDate, draft);

        draft = Draft();
        draft.VatRate = 100.5m;
        AssertOnly("vatRate", "Company.InvalidVatRate", draft);
    }

    [Fact]
    public void A_total_that_would_not_fit_its_column()
        => AssertOnly("lines", PurchaseDraftRules.TotalTooBig, Draft(Line(999_999_999, 9_999_999)));
}
