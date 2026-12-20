namespace Domain.Common;

/// <summary>
/// Aggregates every module's *Permissions class into one catalog. The catalog is fixed for the
/// whole system (D71): no screen adds or deletes a permission. A module adds its class here when
/// its catalog is reviewed — nothing else in the system needs editing.
/// </summary>
public sealed class PermissionCatalog : IPermissionCatalog
{
    public IReadOnlyList<ModulePermissions> Modules { get; }
    public IReadOnlyList<PermissionDefinition> AllPermissions { get; }

    public PermissionCatalog()
    {
        Modules =
        [
            EmployeePermissions.Module,
            GeneralSettingsPermissions.Module,
            SalesPermissions.Module,
            PurchasesPermissions.Module,
            InventoryPermissions.Module,
            LoyaltyPermissions.Module,
            AccountingPermissions.Module,
            AdminPermissions.Module,
        ];

        AllPermissions = Modules.SelectMany(m => m.Permissions).ToList();
    }
}
