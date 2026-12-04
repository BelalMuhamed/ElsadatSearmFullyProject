using Domain.Enums;

namespace Domain.Common;

/// <summary>
/// General Settings module on the permission matrix (contract M1 §1.2): Coupons, Governorates,
/// Cities. Reviewed again with M2.
/// </summary>
public static class GeneralSettingsPermissions
{
    public const string ModuleCode = "GeneralSettings";
    public const string CouponsScreen = "GeneralSettings.Coupons";
    public const string GovernoratesScreen = "GeneralSettings.Governorates";
    public const string CitiesScreen = "GeneralSettings.Cities";

    public const string CouponsView = "GeneralSettings.Coupons.View";
    public const string CouponsCreate = "GeneralSettings.Coupons.Create";
    public const string CouponsUpdate = "GeneralSettings.Coupons.Update";

    public const string GovernoratesView = "GeneralSettings.Governorates.View";
    public const string GovernoratesCreate = "GeneralSettings.Governorates.Create";
    public const string GovernoratesUpdate = "GeneralSettings.Governorates.Update";

    public const string CitiesView = "GeneralSettings.Cities.View";
    public const string CitiesCreate = "GeneralSettings.Cities.Create";
    public const string CitiesUpdate = "GeneralSettings.Cities.Update";

    private static readonly PermissionActionDefinition[] ViewCreateUpdate =
    [
        new(PermissionAction.View),
        new(PermissionAction.Create),
        new(PermissionAction.Update),
    ];

    public static readonly ModulePermissions Module = new()
    {
        ModuleCode = ModuleCode,
        NameAr = "الإعدادات العامة",
        NameEn = "General settings",
        SortOrder = 20,
        Screens =
        [
            new(CouponsScreen, "الكوبونات", "Coupons", 10, ViewCreateUpdate),
            new(GovernoratesScreen, "المحافظات", "Governorates", 20, ViewCreateUpdate),
            new(CitiesScreen, "المدن", "Cities", 30, ViewCreateUpdate),
        ]
    };
}
