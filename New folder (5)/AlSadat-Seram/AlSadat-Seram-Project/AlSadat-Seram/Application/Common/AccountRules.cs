using Domain.Enums;

namespace Application.Common;

/// <summary>What the rules need to know about one account (contract M3 §1.2, §2.1).</summary>
/// <param name="SystemCode">Its system identity, or null for an account made on screen 39.</param>
/// <param name="IsActive">Whether it takes new entries.</param>
/// <param name="IsLeaf">True while it has no sub-accounts.</param>
/// <param name="HasLines">True when any journal line (draft or posted) hits it.</param>
/// <param name="IsLinkedToParty">True when a customer, supplier or rep owns it.</param>
/// <param name="Balance">Its balance with every sub-account, posted lines only.</param>
/// <param name="HasActiveChildren">True when an active sub-account sits under it.</param>
/// <param name="ParentIsActive">False when its parent is deactivated.</param>
public sealed record AccountState(
    SystemAccountCode? SystemCode,
    bool IsActive,
    bool IsLeaf,
    bool HasLines,
    bool IsLinkedToParty,
    decimal Balance,
    bool HasActiveChildren,
    bool ParentIsActive);

/// <summary>Why a sub-account can't be added under an account.</summary>
public enum AddChildBlock
{
    None,
    Inactive,
    ChildrenAreAutomatic,
    LinkedToParty,
    HasEntries
}

/// <summary>Why an account can't be deactivated.</summary>
public enum DeactivateBlock
{
    None,
    SystemAccount,
    LinkedToParty,
    HasBalance,
    HasActiveChildren
}

/// <summary>
/// The chart-of-accounts rules (contract M3 §1.2, §2.1, D111), pure so the screen's reasons and the
/// endpoints' refusals come from one place.
/// </summary>
public static class AccountRules
{
    /// <summary>The system parents whose sub-accounts are made only with their party (D111 point 4).</summary>
    public static readonly IReadOnlySet<SystemAccountCode> AutomaticParents = new HashSet<SystemAccountCode>
    {
        SystemAccountCode.ReceivablesParent,
        SystemAccountCode.SuppliersParent,
        SystemAccountCode.RepCustody
    };

    /// <summary>True when the parent's sub-accounts come only with a customer, supplier or rep.</summary>
    public static bool ChildrenAreAutomatic(SystemAccountCode? systemCode)
        => systemCode is { } code && AutomaticParents.Contains(code);

    /// <summary>The first reason a sub-account can't go under <paramref name="parent"/>, or <see cref="AddChildBlock.None"/>.</summary>
    public static AddChildBlock AddChildBlocker(AccountState parent)
    {
        if (!parent.IsActive)
            return AddChildBlock.Inactive;
        if (ChildrenAreAutomatic(parent.SystemCode))
            return AddChildBlock.ChildrenAreAutomatic;
        if (parent.IsLinkedToParty)
            return AddChildBlock.LinkedToParty;
        if (parent.IsLeaf && parent.HasLines)
            return AddChildBlock.HasEntries;
        return AddChildBlock.None;
    }

    /// <summary>The first reason <paramref name="account"/> can't be deactivated, or <see cref="DeactivateBlock.None"/> (D111 point 5).</summary>
    public static DeactivateBlock DeactivateBlocker(AccountState account)
    {
        if (account.SystemCode is not null)
            return DeactivateBlock.SystemAccount;
        if (account.IsLinkedToParty)
            return DeactivateBlock.LinkedToParty;
        if (account.Balance != 0m)
            return DeactivateBlock.HasBalance;
        if (account.HasActiveChildren)
            return DeactivateBlock.HasActiveChildren;
        return DeactivateBlock.None;
    }

    /// <summary>
    /// True when a sub-account of <paramref name="kind"/> may sit under a parent whose sort key is
    /// <paramref name="parentSortKey"/>: a treasury or a bank only inside «النقدية والبنوك».
    /// </summary>
    /// <param name="cashAndBanksSortKey">The sort key of «النقدية والبنوك».</param>
    public static bool KindAllowed(AccountKind kind, string parentSortKey, string cashAndBanksSortKey)
        => kind == AccountKind.Normal
           || parentSortKey == cashAndBanksSortKey
           || parentSortKey.StartsWith(cashAndBanksSortKey + ".", StringComparison.Ordinal);

    /// <summary>
    /// True when a treasury or a bank may be added under the account whose sort key is <paramref name="sortKey"/>,
    /// so screen 39 asks for the kind (D116).
    /// </summary>
    /// <param name="cashAndBanksSortKey">The sort key of «النقدية والبنوك»; null when it is missing.</param>
    public static bool AllowsCashOrBank(string sortKey, string? cashAndBanksSortKey)
        => cashAndBanksSortKey is not null && KindAllowed(AccountKind.Cash, sortKey, cashAndBanksSortKey);

    /// <summary>True when the account with <paramref name="sortKey"/> sits somewhere under <paramref name="parentSortKey"/>.</summary>
    public static bool IsUnder(string sortKey, string parentSortKey)
        => sortKey.StartsWith(parentSortKey + ".", StringComparison.Ordinal);

    /// <summary>
    /// The parents a picker's search shows as locked headers (D122): only those with at least one of the
    /// offered accounts under them, so a header never stands alone.
    /// </summary>
    /// <param name="matchedParentKeys">Sort keys of the parents whose code or name matched the search.</param>
    /// <param name="offeredKeys">Sort keys of the postable accounts the answer holds.</param>
    public static IReadOnlyList<string> ParentsToShow(IEnumerable<string> matchedParentKeys, IReadOnlyCollection<string> offeredKeys)
        => matchedParentKeys.Where(parent => offeredKeys.Any(key => IsUnder(key, parent))).ToList();
}
