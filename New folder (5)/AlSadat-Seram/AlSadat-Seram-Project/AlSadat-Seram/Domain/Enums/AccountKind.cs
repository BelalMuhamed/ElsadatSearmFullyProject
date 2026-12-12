namespace Domain.Enums;

/// <summary>
/// What an account is used for (contract M3 §1.2). Stored as <c>tinyint</c> on <c>Accounts.Kind</c>:
/// never renumber a member. A treasury or a bank is a sub-account of «النقدية والبنوك»; vouchers and
/// expenses (M8) pay from those only.
/// </summary>
public enum AccountKind : byte
{
    /// <summary>Any other account.</summary>
    Normal = 0,

    /// <summary>A treasury (خزنة).</summary>
    Cash = 1,

    /// <summary>A bank account (بنك).</summary>
    Bank = 2
}
