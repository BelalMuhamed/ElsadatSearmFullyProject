namespace Domain.Enums;

/// <summary>
/// A column of the permission matrix (screens 11–13): what a permission lets the user do on its
/// screen. Stored as <c>tinyint</c> on <c>Permissions.Action</c> and spelled in the code
/// (<c>Admin.Users.View</c>), so never rename or renumber a member.
/// </summary>
public enum PermissionAction : byte
{
    /// <summary>عرض.</summary>
    View = 1,

    /// <summary>إضافة.</summary>
    Create = 2,

    /// <summary>تعديل.</summary>
    Update = 3,

    /// <summary>حذف.</summary>
    Delete = 4,

    /// <summary>تأكيد.</summary>
    Confirm = 5,

    /// <summary>موافقة.</summary>
    Approve = 6,

    /// <summary>تصدير.</summary>
    Export = 7,

    /// <summary>طباعة.</summary>
    Print = 8,

    /// <summary>ترحيل (a journal entry, contract M3 §1.8).</summary>
    Post = 9,

    /// <summary>عكس (a posted entry, contract M3 §1.8).</summary>
    Reverse = 10,

    /// <summary>استيراد (Excel, contract M4 §1.11).</summary>
    Import = 11,

    /// <summary>عرض التكلفة: costs and stock values (contract M4 §1.11).</summary>
    ViewCost = 12,

    /// <summary>إدارة: add, edit, deactivate and delete in one cell (contract M4 §1.11).</summary>
    Manage = 13,

    /// <summary>إيقاف وتشغيل (a warehouse, contract M4 §1.11; a party, contract M5 §1.9).</summary>
    Deactivate = 14,

    /// <summary>عرض الرصيد: a party's balance and statement (contract M5 §1.9).</summary>
    ViewBalance = 15,

    /// <summary>عرض الأسعار: what we buy at (contract M6 §1.9, D174).</summary>
    ViewPrices = 16
}
