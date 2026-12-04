namespace Domain.Enums;

/// <summary>
/// What a user's own permission row does to their category (contract M1 §1.4): no row = «as the
/// category».
/// </summary>
public enum PermissionOverrideKind : byte
{
    /// <summary>Added on top of the category (زيادة).</summary>
    Grant = 1,

    /// <summary>Taken away from the category (شيل). Never on a baseline permission.</summary>
    Revoke = 2
}
