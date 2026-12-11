using Domain.Enums;

namespace Domain.Common;

/// <summary>
/// The Employees screen of the HR module on the permission matrix (contract M1 §1.2). Codes are
/// the single source of truth: seeded into <c>Permissions</c> by code and referenced by
/// <c>[Authorize(Policy = ...)]</c>. Never hand-type the literal string anywhere else.
/// Reviewed again with M9.
/// </summary>
public static class EmployeePermissions
{
    public const string ModuleCode = "HR";
    public const string EmployeesScreen = "HR.Employees";

    public const string View = "HR.Employees.View";
    public const string Create = "HR.Employees.Create";
    public const string Update = "HR.Employees.Update";
    public const string Delete = "HR.Employees.Delete";

    private static readonly SeedPermissionCategory[] HrEmployee = [SeedPermissionCategory.HrEmployee];

    public static readonly ModulePermissions Module = new()
    {
        ModuleCode = ModuleCode,
        NameAr = "الموارد البشرية",
        NameEn = "Human resources",
        SortOrder = 10,
        Screens =
        [
            new(EmployeesScreen, "الموظفين", "Employees", 10,
            [
                new(PermissionAction.View, SeedCategories: HrEmployee),
                new(PermissionAction.Create, SeedCategories: HrEmployee),
                new(PermissionAction.Update, SeedCategories: HrEmployee),
                new(PermissionAction.Delete, SeedCategories: HrEmployee),
            ]),
            DepartmentPermissions.Screen,
        ]
    };
}
