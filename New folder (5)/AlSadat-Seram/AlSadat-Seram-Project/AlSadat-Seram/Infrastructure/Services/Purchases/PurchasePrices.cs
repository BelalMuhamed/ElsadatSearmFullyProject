using Application.Services.contract.CurrentUserService;
using Domain.Common;

namespace Infrastructure.Services.Purchases;

/// <summary>Who reads the amounts of purchases (contract M6 §1.9, D174); for anyone else they leave the API as null.</summary>
public static class PurchasePrices
{
    /// <summary>The reader holds one of <see cref="PermissionPolicies.PurchasePricesCodes"/>.</summary>
    public static bool CanSee(ICurrentUserService user) => PermissionPolicies.PurchasePricesCodes.Any(user.HasPermission);
}
