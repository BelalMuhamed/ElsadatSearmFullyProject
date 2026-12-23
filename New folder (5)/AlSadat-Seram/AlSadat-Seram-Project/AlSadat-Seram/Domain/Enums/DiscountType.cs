namespace Domain.Enums;

/// <summary>How a discount was typed (contract M6 §1.2). Stored as <c>tinyint</c>: never renumber a member.</summary>
public enum DiscountType : byte
{
    /// <summary>نسبة, 0–100.</summary>
    Percent = 1,

    /// <summary>مبلغ.</summary>
    Amount = 2
}
