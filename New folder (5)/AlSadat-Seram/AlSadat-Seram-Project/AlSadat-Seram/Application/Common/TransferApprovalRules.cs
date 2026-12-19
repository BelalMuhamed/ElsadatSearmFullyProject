namespace Application.Common;

/// <summary>The rules of asking for goods out of someone else's warehouse (D146) — pure.</summary>
public static class TransferApprovalRules
{
    /// <summary>True when the user moves goods out of the warehouse at once: they keep it, or may approve transfers.</summary>
    public static bool CanTransferAtOnce(string? keeperUserId, string userId, bool canApprove)
        => canApprove || string.Equals(keeperUserId, userId, StringComparison.Ordinal);
}
