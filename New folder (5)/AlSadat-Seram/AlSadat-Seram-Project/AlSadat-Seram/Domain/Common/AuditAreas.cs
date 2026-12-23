namespace Domain.Common;

/// <summary>
/// Stable keys for the change log's «الشاشة» column (stored in <c>AuditEntry.Area</c>; the UI
/// translates them). Each module adds its own when it marks its entities <see cref="AuditedAttribute"/>.
/// Never rename a value: old lines keep it.
/// </summary>
public static class AuditAreas
{
    public const string Products = "Products";
    public const string Suppliers = "Suppliers";

    /// <summary>Purchase invoices and returns (contract M6 §2.10).</summary>
    public const string Purchases = "Purchases";

    /// <summary>Customers (contract M5 §1.9).</summary>
    public const string Customers = "Customers";

    /// <summary>Plumbers (contract M5 §1.9).</summary>
    public const string Plumbers = "Plumbers";

    public const string Accounting = "Accounting";
    public const string Approvals = "Approvals";
    public const string PermissionCategories = "PermissionCategories";
    public const string UserPermissions = "UserPermissions";
    public const string Users = "Users";
    public const string Regions = "Regions";
    public const string CompanyProfile = "CompanyProfile";
    public const string LeaveTypes = "LeaveTypes";
    public const string Departments = "Departments";

    /// <summary>Product categories and warehouses (contract M4 §1.1).</summary>
    public const string Inventory = "Inventory";
}
