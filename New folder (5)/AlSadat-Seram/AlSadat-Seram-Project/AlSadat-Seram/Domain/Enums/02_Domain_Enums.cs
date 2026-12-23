// File: Domain/Enums/SystemAccountCode.cs
// Stable identifiers for accounts the system depends on.
// Adding a new system account = add an enum member + seed it. No magic strings.

namespace Domain.Enums
{
    public enum SystemAccountCode
    {
        // Roots
        AssetsRoot = 1,
        LiabilitiesRoot = 2,
        EquityRoot = 3,
        IncomeRoot = 4,
        ExpensesRoot = 5,

        // Branches
        CurrentAssets = 10,
        ReceivablesParent = 11,    // المدينون — parent for customer sub-accounts
        SuppliersParent = 12,      // الموردين — parent for supplier sub-accounts

        // Leaves used by code
        Cash = 20,                 // النقدية
        Inventory = 21,            // المخزون
        Capital = 22,              // رأس المال
        SalesRevenue = 23,         // مبيعات المنتجات
        SalariesExpense = 24,      // رواتب الموظفين
        CostOfGoodsSold = 25,      // تكلفة البضاعة المباعة

        // Added in M3 (contract M3 §1.3). Never renumber a member, only add.
        CashAndBanks = 30,          // النقدية والبنوك (parent of treasuries and banks)
        RepCustody = 31,            // عهد المناديب (parent: one sub-account per rep)
        EmployeeLoans = 32,         // قروض الموظفين
        PurchaseVat = 33,           // ضريبة المشتريات
        SalesVatPayable = 34,       // ضريبة المبيعات المستحقة
        SalariesPayable = 35,       // رواتب مستحقة
        OpeningBalances = 36,       // أرصدة افتتاحية
        SalesReturns = 37,          // مرتجعات المبيعات (contra-income, debit nature)
        OperatingExpenses = 38,     // مصروفات تشغيل (parent)
        SellingExpenses = 39,       // مصروفات بيع وتوزيع (parent)
        LoyaltyCouponsExpense = 40, // مصروف كوبونات الولاء
        GiftsExpense = 41,          // هدايا
        StockCountDifferences = 42, // فروقات الجرد

        // Added in M6 (contract M6 §1.8, D165).
        PurchaseReturnDifferences = 43 // فروقات مرتجعات الشراء
    }
}

// File: Domain/Enums/AccountNature.cs
namespace Domain.Enums
{
    public enum AccountNature
    {
        Debit = 1,
        Credit = 2
    }

    public static class AccountTypesExtensions
    {
        /// <summary>
        /// Normal balance side for a given account type.
        /// Assets & Expenses: Debit. Liabilities, Equity, Income: Credit.
        /// </summary>
        public static AccountNature Nature(this AccountTypes type) => type switch
        {
            AccountTypes.Assets => AccountNature.Debit,
            AccountTypes.Expenses => AccountNature.Debit,
            AccountTypes.Liabilities => AccountNature.Credit,
            AccountTypes.Equity => AccountNature.Credit,
            AccountTypes.Income => AccountNature.Credit,
            _ => AccountNature.Debit
        };

        /// <summary>
        /// Normal balance side of an account: its type's, except the contra accounts (contract M3 §1.5):
        /// «مرتجعات المبيعات» is income with a debit nature.
        /// </summary>
        public static AccountNature Nature(this AccountTypes type, SystemAccountCode? systemCode)
            => systemCode == SystemAccountCode.SalesReturns ? AccountNature.Debit : type.Nature();
    }
}
