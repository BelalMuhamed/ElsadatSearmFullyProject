namespace Domain.Enums;

/// <summary>نوع العميل (contract M5 §1.2). Stored as <c>tinyint</c>: never renumber a member.</summary>
public enum CustomerType : byte
{
    /// <summary>موزّع.</summary>
    Distributor = 1,

    /// <summary>وكيل.</summary>
    Agent = 2,

    /// <summary>تاجر.</summary>
    Merchant = 3
}
