using Domain.Enums;

namespace Infrastructure.Data;

/// <summary>A system account of the chart of accounts as the seed knows it.</summary>
/// <param name="Id">Its id in a new database; the first 14 keep the ids old services still use (8, 10).</param>
/// <param name="Code">Its dotted code (D9).</param>
/// <param name="SystemCode">Its stable identity.</param>
/// <param name="NameAr">Arabic name.</param>
/// <param name="NameEn">English name.</param>
/// <param name="Type">Its account type.</param>
/// <param name="Parent">The system account it sits under; null for the five roots.</param>
/// <param name="IsParent">True when it holds sub-accounts.</param>
/// <param name="Kind">Treasury, bank or normal.</param>
internal sealed record SystemAccountSeed(
    int Id,
    string Code,
    SystemAccountCode SystemCode,
    string NameAr,
    string NameEn,
    AccountTypes Type,
    SystemAccountCode? Parent,
    bool IsParent,
    AccountKind Kind = AccountKind.Normal);

/// <summary>
/// Every account the system posts to (contract M3 §1.3), parents before their children. A new
/// database gets them all with these ids; an existing one gets the missing ones, matched by
/// <see cref="SystemAccountSeed.SystemCode"/> (the migration <c>M3Accounts</c> already reshaped the old ones).
/// </summary>
internal static class SystemAccountSeeds
{
    /// <summary>The system accounts, parents first.</summary>
    public static readonly IReadOnlyList<SystemAccountSeed> All =
    [
        new(1, "1", SystemAccountCode.AssetsRoot, "الأصول", "Assets", AccountTypes.Assets, null, true),
        new(2, "2", SystemAccountCode.LiabilitiesRoot, "الخصوم", "Liabilities", AccountTypes.Liabilities, null, true),
        new(3, "3", SystemAccountCode.EquityRoot, "حقوق الملكية", "Equity", AccountTypes.Equity, null, true),
        new(4, "4", SystemAccountCode.IncomeRoot, "الإيرادات", "Income", AccountTypes.Income, null, true),
        new(5, "5", SystemAccountCode.ExpensesRoot, "المصروفات", "Expenses", AccountTypes.Expenses, null, true),

        new(6, "1.1", SystemAccountCode.CurrentAssets, "الأصول المتداولة", "Current assets", AccountTypes.Assets, SystemAccountCode.AssetsRoot, true),
        new(15, "1.1.1", SystemAccountCode.CashAndBanks, "النقدية والبنوك", "Cash and banks", AccountTypes.Assets, SystemAccountCode.CurrentAssets, true),
        new(7, "1.1.1.1", SystemAccountCode.Cash, "الخزنة الرئيسية", "Main treasury", AccountTypes.Assets, SystemAccountCode.CashAndBanks, false, AccountKind.Cash),
        new(8, "1.1.2", SystemAccountCode.ReceivablesParent, "العملاء", "Customers", AccountTypes.Assets, SystemAccountCode.CurrentAssets, true),
        new(9, "1.1.3", SystemAccountCode.Inventory, "المخزون", "Inventory", AccountTypes.Assets, SystemAccountCode.CurrentAssets, false),
        new(16, "1.1.4", SystemAccountCode.RepCustody, "عهد المناديب", "Sales-rep custody", AccountTypes.Assets, SystemAccountCode.CurrentAssets, true),
        new(17, "1.1.5", SystemAccountCode.EmployeeLoans, "قروض الموظفين", "Employee loans", AccountTypes.Assets, SystemAccountCode.CurrentAssets, false),
        new(18, "1.1.6", SystemAccountCode.PurchaseVat, "ضريبة المشتريات", "Purchase VAT", AccountTypes.Assets, SystemAccountCode.CurrentAssets, false),

        new(10, "2.1", SystemAccountCode.SuppliersParent, "الموردين", "Suppliers", AccountTypes.Liabilities, SystemAccountCode.LiabilitiesRoot, true),
        new(19, "2.2", SystemAccountCode.SalesVatPayable, "ضريبة المبيعات المستحقة", "Sales VAT payable", AccountTypes.Liabilities, SystemAccountCode.LiabilitiesRoot, false),
        new(20, "2.3", SystemAccountCode.SalariesPayable, "رواتب مستحقة", "Salaries payable", AccountTypes.Liabilities, SystemAccountCode.LiabilitiesRoot, false),

        new(11, "3.1", SystemAccountCode.Capital, "رأس المال", "Capital", AccountTypes.Equity, SystemAccountCode.EquityRoot, false),
        new(21, "3.2", SystemAccountCode.OpeningBalances, "أرصدة افتتاحية", "Opening balances", AccountTypes.Equity, SystemAccountCode.EquityRoot, false),

        new(12, "4.1", SystemAccountCode.SalesRevenue, "مبيعات المنتجات", "Product sales", AccountTypes.Income, SystemAccountCode.IncomeRoot, false),
        new(22, "4.2", SystemAccountCode.SalesReturns, "مرتجعات المبيعات", "Sales returns", AccountTypes.Income, SystemAccountCode.IncomeRoot, false),

        new(13, "5.1", SystemAccountCode.SalariesExpense, "رواتب الموظفين", "Salaries", AccountTypes.Expenses, SystemAccountCode.ExpensesRoot, false),
        new(14, "5.2", SystemAccountCode.CostOfGoodsSold, "تكلفة البضاعة المباعة", "Cost of goods sold", AccountTypes.Expenses, SystemAccountCode.ExpensesRoot, false),
        new(23, "5.3", SystemAccountCode.OperatingExpenses, "مصروفات تشغيل", "Operating expenses", AccountTypes.Expenses, SystemAccountCode.ExpensesRoot, true),
        new(24, "5.4", SystemAccountCode.SellingExpenses, "مصروفات بيع وتوزيع", "Selling and distribution", AccountTypes.Expenses, SystemAccountCode.ExpensesRoot, true),
        new(25, "5.4.1", SystemAccountCode.LoyaltyCouponsExpense, "مصروف كوبونات الولاء", "Loyalty coupons", AccountTypes.Expenses, SystemAccountCode.SellingExpenses, false),
        new(26, "5.5", SystemAccountCode.GiftsExpense, "هدايا", "Gifts", AccountTypes.Expenses, SystemAccountCode.ExpensesRoot, false),
        new(27, "5.6", SystemAccountCode.StockCountDifferences, "فروقات الجرد", "Stock count differences", AccountTypes.Expenses, SystemAccountCode.ExpensesRoot, false),
        new(28, "5.7", SystemAccountCode.PurchaseReturnDifferences, "فروقات مرتجعات الشراء", "Purchase return differences", AccountTypes.Expenses, SystemAccountCode.ExpensesRoot, false),
    ];
}
