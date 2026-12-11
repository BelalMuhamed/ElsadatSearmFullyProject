using Domain.Enums;

namespace Domain.Common;

/// <summary>The Departments screen of the HR module (contract M2 §1.8, D97, D100).</summary>
public static class DepartmentPermissions
{
    public const string DepartmentsScreen = "HR.Departments";

    /// <summary>The departments and how many employees each has.</summary>
    public const string View = "HR.Departments.View";

    /// <summary>Add a department.</summary>
    public const string Create = "HR.Departments.Create";

    /// <summary>Rename, deactivate or reactivate a department.</summary>
    public const string Update = "HR.Departments.Update";

    /// <summary>Delete a department nobody is in.</summary>
    public const string Delete = "HR.Departments.Delete";

    private static readonly SeedPermissionCategory[] HrEmployee = [SeedPermissionCategory.HrEmployee];

    /// <summary>Its row of the matrix, listed by <see cref="EmployeePermissions.Module"/>.</summary>
    public static readonly PermissionScreenDefinition Screen =
        new(DepartmentsScreen, "الأقسام", "Departments", 20,
        [
            new(PermissionAction.View, SeedCategories: HrEmployee),
            new(PermissionAction.Create, SeedCategories: HrEmployee),
            new(PermissionAction.Update, SeedCategories: HrEmployee),
            new(PermissionAction.Delete, SeedCategories: HrEmployee),
        ]);
}
