using Domain.Common;
using Domain.Enums;
using System.Reflection;
using Xunit;

namespace Application.UnitTests.Common;

/// <summary>Unit tests for the permission matrix in code (contract M1 §1.2, §1.3) — pure, no DB.</summary>
public class PermissionCatalogTests
{
    private static readonly PermissionCatalog Catalog = new();

    [Fact]
    public void Every_code_is_its_screen_code_and_action()
    {
        foreach (var permission in Catalog.AllPermissions)
            Assert.Equal($"{permission.ScreenCode}.{permission.Definition.Action}", permission.Code);
    }

    [Fact]
    public void Every_screen_code_starts_with_its_module_code()
    {
        foreach (var module in Catalog.Modules)
            foreach (var screen in module.Screens)
                Assert.StartsWith(module.ModuleCode + ".", screen.Code);
    }

    [Fact]
    public void Codes_are_unique()
    {
        Assert.Equal(Catalog.AllPermissions.Count, Catalog.AllPermissions.Select(p => p.Code).Distinct().Count());
        var screens = Catalog.Modules.SelectMany(m => m.Screens).Select(s => s.Code).ToList();
        Assert.Equal(screens.Count, screens.Distinct().Count());
        Assert.Equal(Catalog.Modules.Count, Catalog.Modules.Select(m => m.ModuleCode).Distinct().Count());
    }

    [Fact]
    public void A_screen_has_each_action_once()
    {
        foreach (var screen in Catalog.Modules.SelectMany(m => m.Screens))
            Assert.Equal(screen.Actions.Count, screen.Actions.Select(a => a.Action).Distinct().Count());
    }

    [Fact]
    public void Codes_fit_their_columns()
    {
        foreach (var screen in Catalog.Modules.SelectMany(m => m.Screens))
            Assert.True(screen.Code.Length <= Domain.Entities.Authorization.PermissionScreen.CodeMaxLength, screen.Code);
        foreach (var permission in Catalog.AllPermissions)
            Assert.True(permission.Code.Length <= Domain.Entities.Authorization.Permission.CodeMaxLength, permission.Code);
    }

    [Theory]
    [InlineData(typeof(AdminPermissions))]
    [InlineData(typeof(EmployeePermissions))]
    [InlineData(typeof(DepartmentPermissions))]
    [InlineData(typeof(GeneralSettingsPermissions))]
    [InlineData(typeof(AccountingPermissions))]
    [InlineData(typeof(InventoryPermissions))]
    [InlineData(typeof(SalesPermissions))]
    [InlineData(typeof(PurchasesPermissions))]
    [InlineData(typeof(LoyaltyPermissions))]
    public void Every_policy_constant_is_in_the_catalog(Type permissionsClass)
    {
        var codes = Catalog.AllPermissions.Select(p => p.Code).ToHashSet();
        var constants = permissionsClass
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string) && !f.Name.EndsWith("Screen") && f.Name != "ModuleCode")
            .Select(f => (string)f.GetRawConstantValue()!)
            .ToList();

        Assert.NotEmpty(constants);
        Assert.All(constants, code => Assert.Contains(code, codes));
    }

    [Fact]
    public void Admin_module_has_the_codes_of_the_contracts() // D64, D97
    {
        var admin = Catalog.AllPermissions.Where(p => p.Code.StartsWith(AdminPermissions.ModuleCode + ".")).ToList();

        Assert.Equal(
            new[]
            {
                AdminPermissions.UsersView, AdminPermissions.UsersUpdate, AdminPermissions.UsersDelete, AdminPermissions.UsersExport,
                AdminPermissions.UserPermissionsView, AdminPermissions.UserPermissionsUpdate,
                AdminPermissions.PermissionCategoriesView, AdminPermissions.PermissionCategoriesCreate,
                AdminPermissions.PermissionCategoriesUpdate, AdminPermissions.PermissionCategoriesDelete,
                AdminPermissions.PermissionRequestsApprove, AdminPermissions.PasswordResetsApprove,
                AdminPermissions.CompanyProfileView, AdminPermissions.CompanyProfileUpdate,
                AdminPermissions.RegionsView, AdminPermissions.RegionsCreate, AdminPermissions.RegionsUpdate, AdminPermissions.RegionsDelete,
                AdminPermissions.LeaveTypesView, AdminPermissions.LeaveTypesCreate, AdminPermissions.LeaveTypesUpdate, AdminPermissions.LeaveTypesDelete,
                AdminPermissions.ChangeLogView, AdminPermissions.ChangeLogExport,
            }.Order(),
            admin.Select(p => p.Code).Order());

        Assert.Equal(
            new[]
            {
                AdminPermissions.UsersDelete, AdminPermissions.UserPermissionsUpdate,
                AdminPermissions.PermissionCategoriesUpdate, AdminPermissions.PermissionCategoriesDelete,
                AdminPermissions.PermissionRequestsApprove, AdminPermissions.PasswordResetsApprove,
                AdminPermissions.CompanyProfileUpdate, AdminPermissions.ChangeLogView, AdminPermissions.ChangeLogExport,
            }.Order(),
            admin.Where(p => p.Definition.IsSensitive).Select(p => p.Code).Order());
    }

    [Fact]
    public void The_two_old_hr_codes_are_gone() // D64
    {
        var codes = Catalog.AllPermissions.Select(p => p.Code).ToHashSet();
        Assert.DoesNotContain("HR.Employees.AssignPermissions", codes);
        Assert.DoesNotContain("HR.Employees.RevokeSessions", codes);
    }

    [Fact]
    public void Governorates_and_cities_became_regions() // D97
    {
        var codes = Catalog.AllPermissions.Select(p => p.Code).ToList();
        Assert.DoesNotContain(codes, code => code.StartsWith("GeneralSettings.Governorates") || code.StartsWith("GeneralSettings.Cities"));
    }

    [Fact]
    public void Hr_employee_category_starts_with_employees_departments_and_leave_types() // contract M1 §1.7, D102
    {
        var seeded = Catalog.AllPermissions
            .Where(p => p.Definition.SeedCategories?.Contains(SeedPermissionCategory.HrEmployee) == true)
            .Select(p => p.Code)
            .Order();

        Assert.Equal(
            new[]
            {
                EmployeePermissions.View, EmployeePermissions.Create, EmployeePermissions.Update, EmployeePermissions.Delete,
                DepartmentPermissions.View, DepartmentPermissions.Create, DepartmentPermissions.Update, DepartmentPermissions.Delete,
                AdminPermissions.LeaveTypesView, AdminPermissions.LeaveTypesCreate, AdminPermissions.LeaveTypesUpdate, AdminPermissions.LeaveTypesDelete,
            }.Order(),
            seeded);
    }

    [Fact]
    public void Accounting_module_has_the_codes_of_the_contract() // contract M3 §1.8, D109, D111
    {
        var accounting = Catalog.AllPermissions.Where(p => p.Code.StartsWith(AccountingPermissions.ModuleCode + ".")).ToList();

        Assert.Equal(
            new[]
            {
                AccountingPermissions.AccountsView, AccountingPermissions.AccountsCreate,
                AccountingPermissions.AccountsUpdate, AccountingPermissions.AccountsExport,
                AccountingPermissions.JournalEntriesView, AccountingPermissions.JournalEntriesCreate,
                AccountingPermissions.JournalEntriesPost, AccountingPermissions.JournalEntriesReverse,
                AccountingPermissions.JournalEntriesExport,
            }.Order(),
            accounting.Select(p => p.Code).Order());
        Assert.Equal([AccountingPermissions.JournalEntriesReverse], accounting.Where(p => p.Definition.IsSensitive).Select(p => p.Code));
    }

    [Fact]
    public void Accountant_category_starts_with_every_accounting_code_but_reverse() // D111
    {
        var seeded = Catalog.AllPermissions
            .Where(p => p.Definition.SeedCategories?.Contains(SeedPermissionCategory.Accountant) == true)
            .Select(p => p.Code)
            .ToList();

        Assert.Equal(8, seeded.Count(code => code.StartsWith(AccountingPermissions.ModuleCode + ".")));
        Assert.DoesNotContain(AccountingPermissions.JournalEntriesReverse, seeded);
    }

    [Theory] // contract M5 §1.9, D156
    [InlineData(SalesPermissions.CustomersScreen, SalesPermissions.CustomersDeactivate, 7)]
    [InlineData(PurchasesPermissions.SuppliersScreen, PurchasesPermissions.SuppliersDeactivate, 7)]
    [InlineData(LoyaltyPermissions.PlumbersScreen, LoyaltyPermissions.PlumbersDeactivate, 6)]
    public void Accountant_category_starts_with_every_party_code_but_deactivate(string screen, string deactivate, int count)
    {
        var codes = Catalog.AllPermissions.Where(p => p.ScreenCode == screen).ToList();

        Assert.Equal(count, codes.Count);
        Assert.Equal([deactivate], codes.Where(p => p.Definition.IsSensitive).Select(p => p.Code));
        Assert.Equal([deactivate], codes
            .Where(p => p.Definition.SeedCategories?.Contains(SeedPermissionCategory.Accountant) != true)
            .Select(p => p.Code));
    }

    [Theory] // contract M6 §1.9, D166
    [InlineData(PurchasesPermissions.InvoicesScreen, PurchasesPermissions.InvoicesConfirm, PurchasesPermissions.InvoicesApprove, 8)] // with ViewPrices, D174
    [InlineData(PurchasesPermissions.ReturnsScreen, PurchasesPermissions.ReturnsConfirm, PurchasesPermissions.ReturnsApprove, 7)]
    public void Confirming_and_cancelling_purchases_and_returns_start_in_no_category(string screen, string confirm, string approve, int count)
    {
        var codes = Catalog.AllPermissions.Where(p => p.ScreenCode == screen).ToList();
        string[] sensitive = [confirm, approve];

        Assert.Equal(count, codes.Count);
        Assert.Equal(sensitive, codes.Where(p => p.Definition.IsSensitive).Select(p => p.Code));
        Assert.Equal(sensitive, codes.Where(p => p.Definition.SeedCategories is null).Select(p => p.Code));
        Assert.All(codes.Where(p => p.Definition.SeedCategories is not null),
            p => Assert.Equal([SeedPermissionCategory.Accountant], p.Definition.SeedCategories!));
    }
}
