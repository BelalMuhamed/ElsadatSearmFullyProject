using Domain.Common;
using Domain.Entities;
using Domain.Entities.Users;
using Infrastructure.Data;
using Infrastructure.Data.Interceptors;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace Application.UnitTests.Common;

/// <summary>
/// Which columns the change log diffs (D29, contract M1 §3.3). Builds the real model with the SQL Server
/// provider; nothing connects to a database.
/// </summary>
public class AuditedColumnsTests
{
    private static readonly IModel Model = BuildModel();

    private static IModel BuildModel()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=unused;Database=unused")
            .Options;
        using var context = new AppDbContext(options);
        return context.Model;
    }

    private static IEntityType Entity<T>() => Model.FindEntityType(typeof(T))!;

    [Fact]
    public void A_user_is_diffed_on_the_listed_account_columns_only()
    {
        var columns = AuditEntriesInterceptor.DiffedColumnsOf(Entity<ApplicationUser>());

        Assert.Equal(
            new[]
            {
                nameof(ApplicationUser.Email), nameof(ApplicationUser.MustChangePassword), nameof(ApplicationUser.PhoneNumber),
                nameof(ApplicationUser.Status), nameof(ApplicationUser.SuspendedReason), nameof(ApplicationUser.UserName)
            },
            columns.Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData(nameof(ApplicationUser.PasswordHash))]
    [InlineData(nameof(ApplicationUser.SecurityStamp))]
    [InlineData(nameof(ApplicationUser.ConcurrencyStamp))]
    [InlineData(nameof(ApplicationUser.LastLoginAt))]
    public void A_user_secret_or_noise_column_is_never_diffed(string column)
        => Assert.DoesNotContain(column, AuditEntriesInterceptor.DiffedColumnsOf(Entity<ApplicationUser>()));

    [Fact]
    public void Without_Only_every_plain_column_is_diffed()
    {
        var columns = AuditEntriesInterceptor.DiffedColumnsOf(Entity<Products>());

        Assert.Equal(
            new[]
            {
                nameof(Products.CategoryId), nameof(Products.Code), nameof(Products.IsActive),
                nameof(Products.MinStockPerWarehouse), nameof(Products.NameAr), nameof(Products.NameEn),
                nameof(Products.PointsPerUnit), nameof(Products.SellingPrice)
            },
            columns.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void A_warehouse_is_diffed_on_its_screen_fields_only()
    {
        var columns = AuditEntriesInterceptor.DiffedColumnsOf(Entity<Warehouse>());

        Assert.Equal(
            new[]
            {
                nameof(Warehouse.IsDefault), nameof(Warehouse.KeeperUserId), nameof(Warehouse.NameAr),
                nameof(Warehouse.NameEn), nameof(Warehouse.Status)
            },
            columns.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void An_entity_without_Audited_has_no_diffed_columns()
        => Assert.Empty(AuditEntriesInterceptor.DiffedColumnsOf(Entity<RefreshToken>()));

    [Fact]
    public void Only_naming_an_unmapped_property_fails()
    {
        var attribute = new AuditedAttribute(AuditAreas.Users) { Only = ["NoSuchColumn"] };

        var error = Assert.Throws<InvalidOperationException>(
            () => AuditEntriesInterceptor.DiffedColumnsOf(Entity<ApplicationUser>(), attribute));
        Assert.Contains("NoSuchColumn", error.Message);
    }
}
