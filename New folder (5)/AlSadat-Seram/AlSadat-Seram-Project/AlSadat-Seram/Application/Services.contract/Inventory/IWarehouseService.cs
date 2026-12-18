using Application.DTOs.Authorization;
using Application.DTOs.Inventory;
using Domain.Common;

namespace Application.Services.contract.Inventory;

/// <summary>Warehouses, screen 35 (contract M4 §1.4, §2.3). Deactivate and activate come in M4-S4 (D129).</summary>
public interface IWarehouseService
{
    /// <summary>Every warehouse, the default first then by name; the inactive ones only when asked.</summary>
    Task<Result<IReadOnlyList<WarehouseDto>>> ListAsync(WarehouseListQuery query, CancellationToken cancellationToken = default);

    /// <summary>
    /// New warehouse → 201 <c>{ id }</c>; the first one is always the default. 409 <c>Warehouse.NameTaken</c>;
    /// 400 <c>Warehouse.InvalidKeeper</c>.
    /// </summary>
    Task<Result<CreatedIdDto>> AddAsync(SaveWarehouseRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Edits a warehouse. 404 <c>Warehouse.NotFound</c>; 409 <c>Warehouse.NameTaken</c>,
    /// <c>Warehouse.DefaultRequired</c> (unsetting the default) or <c>Warehouse.Inactive</c> (an inactive one made default);
    /// 400 <c>Warehouse.InvalidKeeper</c> when the keeper changes to a user who can't keep it.
    /// </summary>
    Task<Result<CreatedIdDto>> UpdateAsync(int id, SaveWarehouseRequest request, CancellationToken cancellationToken = default);
}
