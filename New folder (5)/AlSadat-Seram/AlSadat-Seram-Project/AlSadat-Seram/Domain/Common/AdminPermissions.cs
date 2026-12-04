using Domain.Enums;

namespace Domain.Common;

/// <summary>
/// The «الإدارة» module (contract M1 §1.3, D64): users, a user's permissions, permission
/// categories, permission requests and password resets. 12 codes. Logging in, <c>api/me/*</c> and
/// asking for a permission need no code.
/// </summary>
public static class AdminPermissions
{
    public const string ModuleCode = "Admin";
    public const string UsersScreen = "Admin.Users";
    public const string UserPermissionsScreen = "Admin.UserPermissions";
    public const string PermissionCategoriesScreen = "Admin.PermissionCategories";
    public const string PermissionRequestsScreen = "Admin.PermissionRequests";
    public const string PasswordResetsScreen = "Admin.PasswordResets";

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
        ]
    };
}
