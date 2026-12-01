using Application.Common;
using Domain.Common;
using Xunit;

namespace Application.UnitTests.Common;

/// <summary>Unit tests for <see cref="LocalizedNames"/> (F13) — in-memory LINQ, no DB.</summary>
public class LocalizedNamesTests
{
    private sealed class Named(string nameAr, string? nameEn) : ILocalizedName
    {
        public string NameAr { get; set; } = nameAr;
        public string? NameEn { get; set; } = nameEn;
    }

    private static readonly Named Sadat = new("مخزن السادات", "Sadat warehouse");
    private static readonly Named Cairo = new("مخزن القاهرة", null);
    private static readonly IQueryable<Named> Rows = new[] { Sadat, Cairo }.AsQueryable();

    [Theory]
    [InlineData("en", "Sadat warehouse")]
    [InlineData("EN", "Sadat warehouse")]
    [InlineData("ar", "مخزن السادات")]
    [InlineData(null, "مخزن السادات")]
    public void Pick_follows_the_language(string? language, string expected)
        => Assert.Equal(expected, LocalizedNames.Pick(Sadat.NameAr, Sadat.NameEn, language));

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void English_falls_back_to_arabic(string? nameEn)
        => Assert.Equal("مخزن القاهرة", LocalizedNames.Pick("مخزن القاهرة", nameEn, "en"));

    [Fact]
    public void Selector_falls_back_to_arabic_for_a_missing_english_name()
        => Assert.Equal(["Sadat warehouse", "مخزن القاهرة"], Rows.Select(LocalizedNames.Selector<Named>("en")).ToArray());

    [Fact]
    public void Search_matches_either_language()
    {
        Assert.Equal([Sadat], Rows.WhereNameContains("Sadat").ToArray()); // SQL Server's collation also ignores case
        Assert.Equal([Cairo], Rows.WhereNameContains(" القاهرة ").ToArray());
        Assert.Equal(2, Rows.WhereNameContains("").Count());
    }

    [Fact]
    public void Sort_uses_the_shown_name()
        => Assert.Equal([Sadat, Cairo], Rows.OrderByName("en").ToArray()); // "S…" sorts before Arabic letters

    [Fact]
    public void Apply_trims_and_stores_a_blank_english_name_as_null()
    {
        var entity = new Named("", "");
        LocalizedNames.Apply(entity, "  مخزن طنطا ", "   ");
        Assert.Equal("مخزن طنطا", entity.NameAr);
        Assert.Null(entity.NameEn);
    }

    [Fact]
    public void Apply_refuses_a_blank_arabic_name()
        => Assert.Throws<ArgumentException>(() => LocalizedNames.Apply(new Named("x", null), " ", "Tanta"));
}
