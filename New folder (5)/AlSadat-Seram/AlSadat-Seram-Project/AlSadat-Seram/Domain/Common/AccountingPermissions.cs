using Domain.Enums;

namespace Domain.Common;

/// <summary>
/// The Accounting module: chart of accounts (with the account statement) and journal entries
/// (contract M3 §1.8, D109). The «محاسب» category starts with every code except reversing.
/// </summary>
public static class AccountingPermissions
{
    public const string ModuleCode = "Accounting";
    public const string AccountsScreen = "Accounting.Accounts";
    public const string JournalEntriesScreen = "Accounting.JournalEntries";

    /// <summary>The chart of accounts with balances, an account's details and its statement.</summary>
    public const string AccountsView = "Accounting.Accounts.View";

    /// <summary>Add a sub-account.</summary>
    public const string AccountsCreate = "Accounting.Accounts.Create";

    /// <summary>Rename, deactivate or reactivate an account.</summary>
    public const string AccountsUpdate = "Accounting.Accounts.Update";

    /// <summary>Export the chart of accounts or an account statement.</summary>
    public const string AccountsExport = "Accounting.Accounts.Export";

    /// <summary>The journal entries list and an entry's details.</summary>
    public const string JournalEntriesView = "Accounting.JournalEntries.View";

    /// <summary>Write a manual entry as a draft, edit or delete the draft.</summary>
    public const string JournalEntriesCreate = "Accounting.JournalEntries.Create";

    /// <summary>Post a manual entry.</summary>
    public const string JournalEntriesPost = "Accounting.JournalEntries.Post";

    /// <summary>Reverse a posted manual entry (D110).</summary>
    public const string JournalEntriesReverse = "Accounting.JournalEntries.Reverse";

    /// <summary>Export the journal entries.</summary>
    public const string JournalEntriesExport = "Accounting.JournalEntries.Export";

    private static readonly SeedPermissionCategory[] Accountant = [SeedPermissionCategory.Accountant];

    public static readonly ModulePermissions Module = new()
    {
        ModuleCode = ModuleCode,
        NameAr = "الحسابات",
        NameEn = "Accounting",
        SortOrder = 50,
        Screens =
        [
            new(AccountsScreen, "شجرة الحسابات", "Chart of accounts", 10,
            [
                new(PermissionAction.View, SeedCategories: Accountant),
                new(PermissionAction.Create, SeedCategories: Accountant),
                new(PermissionAction.Update, SeedCategories: Accountant),
                new(PermissionAction.Export, SeedCategories: Accountant),
            ]),
            new(JournalEntriesScreen, "القيود اليومية", "Journal entries", 20,
            [
                new(PermissionAction.View, SeedCategories: Accountant),
                new(PermissionAction.Create, SeedCategories: Accountant),
                new(PermissionAction.Post, SeedCategories: Accountant),
                new(PermissionAction.Reverse, IsSensitive: true),
                new(PermissionAction.Export, SeedCategories: Accountant),
            ]),
        ],
    };
}
