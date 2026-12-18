using Application.DTOs.Inventory;
using Application.DTOs.Settings;
using Domain.Common;

namespace Application.Services.contract.Inventory;

/// <summary>
/// The inventory choices other modules' forms offer (contract M4 §2.8): by name, at most 50, plus the one
/// a form already holds (<c>includeId</c>, as M2 §2.5).
/// </summary>
public interface IInventoryLookupService
{
    /// <summary>Products for the given purpose; 400 <c>Common.Required</c> for a transfer without a warehouse.</summary>
    Task<Result<IReadOnlyList<ProductLookupDto>>> ProductsAsync(ProductLookupQuery query, CancellationToken cancellationToken = default);

    /// <summary>Active product categories.</summary>
    /// <param name="includeId">The one the form holds.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    Task<Result<IReadOnlyList<LookupDto>>> ProductCategoriesAsync(int? includeId, CancellationToken cancellationToken = default);

    /// <summary>Warehouses, the default first.</summary>
    /// <param name="purpose">Movement = active only; Any = all.</param>
    /// <param name="includeId">The one the form holds.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    Task<Result<IReadOnlyList<WarehouseLookupDto>>> WarehousesAsync(WarehouseLookupPurpose purpose, int? includeId, CancellationToken cancellationToken = default);

    /// <summary>Users who may hold the given role.</summary>
    Task<Result<IReadOnlyList<UserLookupDto>>> UsersAsync(UserLookupQuery query, CancellationToken cancellationToken = default);
}
