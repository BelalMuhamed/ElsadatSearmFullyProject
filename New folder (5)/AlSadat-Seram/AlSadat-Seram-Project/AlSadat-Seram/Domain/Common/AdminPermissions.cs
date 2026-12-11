using Domain.Enums;

namespace Domain.Common;

/// <summary>
/// The «الإدارة» module: users, a user's permissions, permission categories, permission requests
/// and password resets (contract M1 §1.3, D64), and the settings screens (contract M2 §1.8, D97).
/// Logging in, <c>api/me/*</c>, <c>api/lookups/*</c> and asking for a permission need no code.
/// </summary>
public static class AdminPermissions
{
    public const string ModuleCode = "Admin";
    public const string UsersScreen = "Admin.Users";
    public const string UserPermissionsScreen = "Admin.UserPermissions";
    public const string PermissionCategoriesScreen = "Admin.PermissionCategories";
    public const string PermissionRequestsScreen = "Admin.PermissionRequests";
    public const string PasswordResetsScreen = "Admin.PasswordResets";
    public const string CompanyProfileScreen = "Admin.CompanyProfile";
    public const string RegionsScreen = "Admin.Regions";
    public const string LeaveTypesScreen = "Admin.LeaveTypes";
    public const string ChangeLogScreen = "Admin.ChangeLog";

    /// <summary>The users list and its counters.</summary>
    public const string UsersView = "Admin.Users.View";

    /// <summary>Change a user's category.</summary>
    public const string UsersUpdate = "Admin.Users.Update";

    /// <summary>Suspend, reactivate, end all sessions. ▲</summary>
    public const string UsersDelete = "Admin.Users.Delete";

    /// <summary>Export the users list.</summary>
    public const string UsersExport = "Admin.Users.Export";

    /// <summary>A user's permission matrix and its history.</summary>
    public const string UserPermissionsView = "Admin.UserPermissions.View";

    /// <summary>Grant/revoke for one user, and «back to the category». ▲</summary>
    public const string UserPermissionsUpdate = "Admin.UserPermissions.Update";

    /// <summary>The categories list and matrix.</summary>
    public const string PermissionCategoriesView = "Admin.PermissionCategories.View";

    /// <summary>A new category or a copy.</summary>
    public const string PermissionCategoriesCreate = "Admin.PermissionCategories.Create";

    /// <summary>Change a category's permissions (affects everyone on it). ▲</summary>
    public const string PermissionCategoriesUpdate = "Admin.PermissionCategories.Update";

    /// <summary>Delete a category nobody is on. ▲</summary>
    public const string PermissionCategoriesDelete = "Admin.PermissionCategories.Delete";

    /// <summary>See and decide <c>PermissionRequest</c> approvals. ▲</summary>
    public const string PermissionRequestsApprove = "Admin.PermissionRequests.Approve";

    /// <summary>See <c>PasswordReset</c> requests and create a temporary password. ▲</summary>
    public const string PasswordResetsApprove = "Admin.PasswordResets.Approve";

    /// <summary>The company details printed on every document (screen 75).</summary>
    public const string CompanyProfileView = "Admin.CompanyProfile.View";

    /// <summary>Change the company details and the logo. ▲</summary>
    public const string CompanyProfileUpdate = "Admin.CompanyProfile.Update";

    /// <summary>Governorates and their cities (screen 76).</summary>
    public const string RegionsView = "Admin.Regions.View";

    /// <summary>Add a governorate or a city, and import cities.</summary>
    public const string RegionsCreate = "Admin.Regions.Create";

    /// <summary>Rename, deactivate or reactivate a governorate or a city.</summary>
    public const string RegionsUpdate = "Admin.Regions.Update";

    /// <summary>Delete a governorate or a city nothing uses.</summary>
    public const string RegionsDelete = "Admin.Regions.Delete";

    /// <summary>Leave types and public holidays (screen 77).</summary>
    public const string LeaveTypesView = "Admin.LeaveTypes.View";

    /// <summary>Add a leave type or a holiday.</summary>
    public const string LeaveTypesCreate = "Admin.LeaveTypes.Create";

    /// <summary>Change a leave type or a holiday.</summary>
    public const string LeaveTypesUpdate = "Admin.LeaveTypes.Update";

    /// <summary>Delete an unused leave type, or a holiday.</summary>
    public const string LeaveTypesDelete = "Admin.LeaveTypes.Delete";

    /// <summary>The whole change log (screen 78, D99). ▲</summary>
    public const string ChangeLogView = "Admin.ChangeLog.View";

    /// <summary>Export the change log. ▲</summary>
    public const string ChangeLogExport = "Admin.ChangeLog.Export";

    private static readonly SeedPermissionCategory[] HrEmployee = [SeedPermissionCategory.HrEmployee];

    public static readonly ModulePermissions Module = new()
    {
        ModuleCode = ModuleCode,
        NameAr = "الإدارة",
        NameEn = "Administration",
        SortOrder = 90,
        Screens =
        [
            new(UsersScreen, "المستخدمين", "Users", 10,
            [
                new(PermissionAction.View),
                new(PermissionAction.Update),
                new(PermissionAction.Delete, IsSensitive: true),
                new(PermissionAction.Export),
            ]),
            new(UserPermissionsScreen, "صلاحيات مستخدم", "User permissions", 20,
            [
                new(PermissionAction.View),
                new(PermissionAction.Update, IsSensitive: true),
            ]),
            new(PermissionCategoriesScreen, "فئات الصلاحيات", "Permission categories", 30,
            [
                new(PermissionAction.View),
                new(PermissionAction.Create),
                new(PermissionAction.Update, IsSensitive: true),
                new(PermissionAction.Delete, IsSensitive: true),
            ]),
            new(PermissionRequestsScreen, "طلبات الصلاحيات", "Permission requests", 40,
            [
                new(PermissionAction.Approve, IsSensitive: true),
            ]),
            new(PasswordResetsScreen, "استرجاع كلمة المرور", "Password resets", 50,
            [
                new(PermissionAction.Approve, IsSensitive: true),
            ]),
            new(CompanyProfileScreen, "بيانات الشركة", "Company details", 60,
            [
                new(PermissionAction.View),
                new(PermissionAction.Update, IsSensitive: true),
            ]),
            new(RegionsScreen, "المناطق", "Regions", 70,
            [
                new(PermissionAction.View),
                new(PermissionAction.Create),
                new(PermissionAction.Update),
                new(PermissionAction.Delete),
            ]),
            new(LeaveTypesScreen, "الإجازات والعطلات", "Leave types and holidays", 80,
            [
                new(PermissionAction.View, SeedCategories: HrEmployee),
                new(PermissionAction.Create, SeedCategories: HrEmployee),
                new(PermissionAction.Update, SeedCategories: HrEmployee),
                new(PermissionAction.Delete, SeedCategories: HrEmployee),
            ]),
            new(ChangeLogScreen, "سجل التغييرات", "Change log", 90,
            [
                new(PermissionAction.View, IsSensitive: true),
                new(PermissionAction.Export, IsSensitive: true),
            ]),
        ]
    };
}
