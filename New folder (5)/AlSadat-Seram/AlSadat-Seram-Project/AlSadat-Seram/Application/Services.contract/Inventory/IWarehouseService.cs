using Application.DTOs.Authorization;
using Application.DTOs.Inventory;
using Domain.Common;

namespace Application.Services.contract.Inventory;

/// <summary>Warehouses, screen 35 (contract M4 §1.4, §2.3).</summary>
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

    /// <summary>
    /// What deactivating would move and the possible targets. Refused like the deactivation itself when the
    /// warehouse can't be deactivated at all (404, 409).
    /// </summary>
    Task<Result<DeactivateWarehousePreviewDto>> DeactivatePreviewAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Moves everything the warehouse holds to the target in one transfer at its cost, then makes it inactive
    /// without a keeper, all in one transaction (closes C13). 404 <c>Warehouse.NotFound</c>; 409
    /// <c>Warehouse.IsDefault</c>, <c>Warehouse.Counting</c>, <c>Warehouse.Inactive</c>,
    /// <c>Warehouse.TargetRequired</c>, <c>Warehouse.TargetInactive</c>; 400 <c>Transfer.SameWarehouse</c>.
    /// </summary>
    Task<Result<DeactivatedWarehouseDto>> DeactivateAsync(int id, DeactivateWarehouseRequest request, CancellationToken cancellationToken = default);

    /// <summary>Makes an inactive warehouse active again, empty and without a keeper; nothing to do for another.</summary>
    Task<Result<CreatedIdDto>> ActivateAsync(int id, CancellationToken cancellationToken = default);
}
