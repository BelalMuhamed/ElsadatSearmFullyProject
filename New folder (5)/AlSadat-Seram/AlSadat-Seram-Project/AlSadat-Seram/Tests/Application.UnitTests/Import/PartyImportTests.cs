using Application.Common;
using Application.Common.Import;
using Domain.Enums;
using Infrastructure.Services.Parties;
using Xunit;
using C = Infrastructure.Services.Parties.CustomerImportDefinition;

namespace Application.UnitTests.Import;

/// <summary>Reading the customers file and finding its cities (contract M5 §2.4), without a database.</summary>
public class PartyImportTests
{
    private static readonly C Customers = new(null!, null!, null!, null!);

    private static readonly PartyRegions Regions = new(
        [new(1, "الغربية", "Gharbia"), new(2, "المنوفية", "Monufia")],
        [
            new(10, 1, "طنطا", "Tanta", true),
            new(11, 1, "الشهداء", null, true),
            new(20, 2, "الشهداء", null, true),
            new(21, 2, "مدينة السادات", "Sadat City", true),
            new(22, 2, "منوف", "Menouf", false),
            new(12, 1, "زفتى", "Zefta", true)
        ]);

    private static ImportRowContext Row(string? phone = "01001234567", string? type = "CustomerType.Merchant", string? discount = null)
    {
        var row = new ImportRowContext(2, new Dictionary<string, string?>
        {
            [PartyImport.NameColumn] = "محلات النجار",
            [PartyImport.PhoneColumn] = phone,
            [C.FirstDiscountColumn] = discount
        });
        if (type is not null)
            row.SetOption(C.TypeColumn, type);
        return row;
    }

    [Theory]
    [InlineData("01001234567")]
    [InlineData("1001234567")]
    [InlineData("+20 100 123 4567")]
    [InlineData("٠١٠٠١٢٣٤٥٦٧")]
    public void A_mobile_is_read_however_Excel_kept_it(string phone)
    {
        var customer = Customers.Parse(Row(phone));

        Assert.NotNull(customer);
        Assert.Equal("01001234567", customer.Party.Phone);
        Assert.Equal(CustomerType.Merchant, customer.Type);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("0", "0")]
    [InlineData("7.555", "7.56")]
    public void An_empty_discount_is_the_general_one_and_zero_is_none(string? cell, string? expected)
        => Assert.Equal(
            expected is null ? null : decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture),
            Customers.Parse(Row(discount: cell))!.FirstDiscount);

    [Fact]
    public void Every_wrong_cell_of_a_row_is_reported_together()
    {
        var row = Row(phone: "0100123", discount: "120");

        Assert.Null(Customers.Parse(row));
        Assert.Equal([C.FirstDiscountColumn, PartyImport.PhoneColumn], row.Errors.Select(e => e.Column));
    }

    [Theory]
    [InlineData(null, "طنطا", 10)]
    [InlineData(null, " tanta ", 10)]
    [InlineData("المنوفية", "الشهداء", 20)]
    [InlineData("gharbia", "الشهداء", 11)]
    [InlineData("الغربية", "زفتي ", 12)]
    [InlineData("الغربيه", "زفتى", 12)]
    [InlineData(null, "مدينه السادات", 21)]
    [InlineData(null, null, null)]
    public void A_city_is_found_by_either_name(string? governorate, string? city, int? expected)
    {
        var (row, party) = Resolve(governorate, city);

        Assert.True(row.IsValid);
        Assert.Equal(expected, party.CityId);
    }

    [Theory]
    [InlineData(null, "الشهداء", "Party.CityAmbiguous", PartyImport.GovernorateColumn)]
    [InlineData(null, "طنطة", "Party.CityNotFoundSuggest", PartyImport.CityColumn)]
    [InlineData(null, "باريس", "Party.CityNotFound", PartyImport.CityColumn)]
    [InlineData("المنوفية", "طنطا", "Party.CityNotFound", PartyImport.CityColumn)]
    [InlineData(null, "منوف", "Party.CityInactive", PartyImport.CityColumn)]
    [InlineData("باريس", "طنطا", "Region.ImportUnknownGovernorate", PartyImport.GovernorateColumn)]
    [InlineData("الغربية", null, "Party.CityRequired", PartyImport.CityColumn)]
    public void A_city_that_cannot_be_told_is_a_row_error(string? governorate, string? city, string key, string column)
    {
        var (row, party) = Resolve(governorate, city);

        Assert.Null(party.CityId);
        var error = Assert.Single(row.Errors);
        Assert.Equal((key, column), (error.MessageKey, error.Column));
    }

    [Theory]
    [InlineData("مدينه السادات", "مدينة السادات")]
    [InlineData("sadat cty", "Sadat City")]
    [InlineData("طنطة", "طنطا")]
    [InlineData("قنا", null)]
    public void The_nearest_name_is_suggested_only_when_near(string typed, string? expected)
        => Assert.Equal(expected, NameMatching.Closest(typed, ["مدينة السادات", "Sadat City", "طنطا"]));

    [Fact]
    public void The_template_offers_the_active_cities_of_each_governorate_together()
    {
        var lists = Regions.Lists("ar");

        Assert.Equal(["الغربية", "المنوفية"], lists[0].Items.Select(i => i.Name));
        Assert.Equal(PartyImport.GovernorateColumn, lists[1].GroupColumn);
        Assert.Equal(["الغربية", "الغربية", "الغربية", "المنوفية", "المنوفية"], lists[1].Items.Select(i => i.Group));
        Assert.DoesNotContain(lists[1].Items, i => i.Name == "منوف");
        Assert.Contains(Regions.Lists("en")[1].Items, i => i == new Application.Services.contract.Import.ImportListItem("Zefta", "Gharbia"));
    }

    [Fact]
    public void Codes_of_a_batch_follow_each_other()
        => Assert.Equal(["1.1.2.11", "1.1.2.12", "1.1.2.13"], AccountCodes.NextChildCodes("1.1.2", ["1.1.2.9", "1.1.2.10"], 3));

    private static (ImportRowContext Row, ImportedParty Party) Resolve(string? governorate, string? city)
    {
        var row = Row();
        var party = new ImportedParty("س", "01001234567", governorate, city, null);
        Regions.Resolve(row, party);
        return (row, party);
    }
}
