using Domain.Enums;

namespace Domain.Common;

/// <summary>
/// General Settings module on the permission matrix: Coupons only. Governorates and Cities became
/// <see cref="AdminPermissions.RegionsScreen"/> in M2 (D97).
/// </summary>
public static class GeneralSettingsPermissions
{
    public const string ModuleCode = "GeneralSettings";
    public const string CouponsScreen = "GeneralSettings.Coupons";

    public const string CouponsView = "GeneralSettings.Coupons.View";
    public const string CouponsCreate = "GeneralSettings.Coupons.Create";
    public const string CouponsUpdate = "GeneralSettings.Coupons.Update";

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
        ]
    };
}
