namespace Domain.Enums;

/// <summary>Where a points entry stands (contract M5 §1.6). Stored as <c>tinyint</c>: never renumber a member.</summary>
public enum LoyaltyEntryStatus : byte
{
    /// <summary>Counted in the wallet's balance.</summary>
    Posted = 1,

    /// <summary>Waiting for an approval; holds nothing back from the balance. Written with M12.</summary>
    Pending = 2,

    /// <summary>A pending entry that was refused; never counted.</summary>
    Cancelled = 3
}
