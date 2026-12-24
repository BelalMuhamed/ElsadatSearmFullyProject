using Application.Services.contract.Authorization;
using Application.Services.contract.CurrentUserService;
using Domain.Common;
using Infrastructure.Services.Purchases;
using System.Security.Claims;
using Xunit;

namespace Application.UnitTests.Purchases;

/// <summary>Who reads the purchase prices (contract M6 §1.9, D174) — pure, no DB.</summary>
public class PurchasePricesTests
{
    [Theory]
    [InlineData(PurchasesPermissions.InvoicesView)]
    [InlineData(PurchasesPermissions.InvoicesExport)]
    [InlineData(PurchasesPermissions.InvoicesDelete)]
    [InlineData(PurchasesPermissions.ReturnsView)]
    [InlineData(PurchasesPermissions.SuppliersViewBalance)]
    [InlineData(InventoryPermissions.StockViewCost)]
    public void Viewing_alone_hides_them(string code)
        => Assert.False(PurchasePrices.CanSee(new Reader(PurchasesPermissions.InvoicesView, code)));

    [Theory]
    [InlineData(PurchasesPermissions.InvoicesViewPrices)]
    [InlineData(PurchasesPermissions.InvoicesCreate)]
    [InlineData(PurchasesPermissions.InvoicesUpdate)]
    [InlineData(PurchasesPermissions.InvoicesConfirm)]
    [InlineData(PurchasesPermissions.InvoicesApprove)]
    [InlineData(PurchasesPermissions.ReturnsCreate)]
    [InlineData(PurchasesPermissions.ReturnsUpdate)]
    [InlineData(PurchasesPermissions.ReturnsConfirm)]
    [InlineData(PurchasesPermissions.ReturnsApprove)]
    public void The_prices_permission_or_work_that_needs_them_shows_them(string code)
        => Assert.True(PurchasePrices.CanSee(new Reader(code)));

    private sealed class Reader(params string[] codes) : ICurrentUserService
    {
        public string? UserId => null;
        public string? IpAddress => null;
        public ClaimsPrincipal? UserPrincipal => null;
        public bool IsAuthenticated => true;
        public UserAccess? Access => null;
        public bool IsSuperAdmin => false;
        public bool HasPermission(string permissionCode) => codes.Contains(permissionCode);
        public string RequireUserId() => throw new InvalidOperationException();
    }
}
