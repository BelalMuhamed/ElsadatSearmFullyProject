namespace Domain.Enums;

/// <summary>
/// The permission categories the M1-S2 migration creates, with these fixed ids, from the old roles
/// (contract M1 §1.7, D63, D69). They are ordinary categories afterwards (renamed, edited, copied);
/// the ids only let the catalog say which category a new permission code starts in
/// (<c>PermissionActionDefinition.SeedCategories</c>). Never renumber a member.
/// </summary>
public enum SeedPermissionCategory
{
    /// <summary>«موظف HR» (was the <c>HR</c> role).</summary>
    HrEmployee = 1,

    /// <summary>«محاسب» (was <c>Accountant</c>).</summary>
    Accountant = 2,

    /// <summary>«أمين مخزن» (was <c>StockManager</c>).</summary>
    Storekeeper = 3,

    /// <summary>«موظف» (was <c>Employee</c>); a new employee starts here (D72).</summary>
    Employee = 4,

    /// <summary>«مندوب» (was <c>Representative</c>); a new sales rep starts here.</summary>
    Representative = 5,

    /// <summary>«عميل» (was <c>Merchant</c>, <c>Distributor</c>, <c>Agent</c>); a new customer starts here.</summary>
    Customer = 6,

    /// <summary>«سبّاك» (was <c>Plumber</c>).</summary>
    Plumber = 7
}

/// <summary>What the code relies on about the seed categories.</summary>
public static class SeedPermissionCategories
{
    /// <summary>
    /// The categories a new account of some type starts in (D72): they can be renamed and edited but
    /// not deleted, or new accounts of that type could not be created.
    /// </summary>
    public static bool IsForNewAccounts(int categoryId) => (SeedPermissionCategory)categoryId is
        SeedPermissionCategory.Employee or SeedPermissionCategory.Representative
        or SeedPermissionCategory.Customer or SeedPermissionCategory.Plumber;
}
