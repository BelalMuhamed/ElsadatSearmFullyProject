using Application.Common;
using Domain.Enums;
using Xunit;

namespace Application.UnitTests.Common;

/// <summary>Chart-of-accounts rules (contract M3 §1.2, §2.1, D111) — pure, no DB.</summary>
public class AccountRulesTests
{
    private static readonly AccountState Normal = new(
        SystemCode: null, IsActive: true, IsLeaf: true, HasLines: false, IsLinkedToParty: false,
        Balance: 0m, HasActiveChildren: false, ParentIsActive: true);

    [Fact]
    public void A_clean_account_takes_children_and_can_be_deactivated()
    {
        Assert.Equal(AddChildBlock.None, AccountRules.AddChildBlocker(Normal));
        Assert.Equal(DeactivateBlock.None, AccountRules.DeactivateBlocker(Normal));
    }

    [Fact]
    public void A_leaf_with_entries_cant_become_a_parent()
        => Assert.Equal(AddChildBlock.HasEntries, AccountRules.AddChildBlocker(Normal with { HasLines = true }));

    [Fact]
    public void A_parent_with_entries_on_its_children_still_takes_children()
        => Assert.Equal(AddChildBlock.None, AccountRules.AddChildBlocker(Normal with { IsLeaf = false, HasLines = true }));

    [Theory]
    [InlineData(SystemAccountCode.ReceivablesParent)]
    [InlineData(SystemAccountCode.SuppliersParent)]
    [InlineData(SystemAccountCode.RepCustody)]
    public void Party_parents_get_children_only_with_their_party(SystemAccountCode code)
        => Assert.Equal(AddChildBlock.ChildrenAreAutomatic, AccountRules.AddChildBlocker(Normal with { SystemCode = code, IsLeaf = false }));

    [Fact]
    public void Inactive_and_party_accounts_take_no_children()
    {
        Assert.Equal(AddChildBlock.Inactive, AccountRules.AddChildBlocker(Normal with { IsActive = false }));
        Assert.Equal(AddChildBlock.LinkedToParty, AccountRules.AddChildBlocker(Normal with { IsLinkedToParty = true }));
    }

    [Fact]
    public void Deactivate_is_blocked_in_this_order()
    {
        Assert.Equal(DeactivateBlock.SystemAccount, AccountRules.DeactivateBlocker(Normal with { SystemCode = SystemAccountCode.Cash, Balance = 5m }));
        Assert.Equal(DeactivateBlock.LinkedToParty, AccountRules.DeactivateBlocker(Normal with { IsLinkedToParty = true, Balance = 5m }));
        Assert.Equal(DeactivateBlock.HasBalance, AccountRules.DeactivateBlocker(Normal with { Balance = -0.01m, HasActiveChildren = true }));
        Assert.Equal(DeactivateBlock.HasActiveChildren, AccountRules.DeactivateBlocker(Normal with { HasActiveChildren = true }));
    }

    [Theory]
    [InlineData(AccountKind.Normal, "0005.0003", true)]
    [InlineData(AccountKind.Bank, "0001.0001.0001", true)]
    [InlineData(AccountKind.Cash, "0001.0001.0001.0003", true)]
    [InlineData(AccountKind.Cash, "0001.0001.0002", false)]
    [InlineData(AccountKind.Bank, "0001.0001.00010", false)]
    public void Treasuries_and_banks_live_under_cash_and_banks(AccountKind kind, string parentSortKey, bool allowed)
        => Assert.Equal(allowed, AccountRules.KindAllowed(kind, parentSortKey, "0001.0001.0001"));

    [Theory]
    [InlineData("0001.0001.0001", "0001.0001.0001", true)]
    [InlineData("0001.0001.0001.0002", "0001.0001.0001", true)]
    [InlineData("0001.0001", "0001.0001.0001", false)]
    [InlineData("0005.0003", "0001.0001.0001", false)]
    [InlineData("0001.0001.0001", null, false)]
    public void The_kind_is_asked_inside_cash_and_banks_only(string sortKey, string? cashAndBanksSortKey, bool asked)
        => Assert.Equal(asked, AccountRules.AllowsCashOrBank(sortKey, cashAndBanksSortKey));

    [Fact]
    public void Sales_returns_is_a_debit_income_account()
    {
        Assert.Equal(AccountNature.Debit, AccountTypes.Income.Nature(SystemAccountCode.SalesReturns));
        Assert.Equal(AccountNature.Credit, AccountTypes.Income.Nature(SystemAccountCode.SalesRevenue));
        Assert.Equal(AccountNature.Credit, AccountTypes.Income.Nature(null));
    }

    [Fact]
    public void Under_means_a_descendant_not_a_code_that_only_starts_the_same()
    {
        Assert.True(AccountRules.IsUnder("0005.0003.0001", "0005.0003"));
        Assert.False(AccountRules.IsUnder("0005.0003", "0005.0003"));
        Assert.False(AccountRules.IsUnder("0005.00031", "0005.0003"));
    }

    [Fact]
    public void A_matched_parent_shows_only_when_an_offered_account_is_under_it()
    {
        var shown = AccountRules.ParentsToShow(["0005.0003", "0005.0004", "0001"], ["0005.0003.0001", "0001.0001.0001"]);
        Assert.Equal(["0005.0003", "0001"], shown);
    }
}
