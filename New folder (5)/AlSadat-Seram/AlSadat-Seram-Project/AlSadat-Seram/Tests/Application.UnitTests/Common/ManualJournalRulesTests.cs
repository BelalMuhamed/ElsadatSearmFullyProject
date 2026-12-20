using Application.Common;
using Domain.Enums;
using Xunit;

namespace Application.UnitTests.Common;

/// <summary>Unit tests for <see cref="ManualJournalRules"/> — pure, no DB.</summary>
public class ManualJournalRulesTests
{
    private static readonly JournalAmounts Shipping = new(3_200m, 0m);
    private static readonly JournalAmounts Maintenance = new(1_840m, 0m);
    private static readonly JournalAmounts Cash = new(0m, 4_920m);

    [Theory]
    [InlineData(3200, 0, true)]
    [InlineData(0, 4920.5, true)]
    [InlineData(0, 0, false)]
    [InlineData(100, 100, false)]
    [InlineData(-5, 0, false)]
    [InlineData(0, -5, false)]
    [InlineData(10.555, 0, false)]
    public void A_line_has_one_positive_amount_with_at_most_two_decimals(double debit, double credit, bool valid)
        => Assert.Equal(valid, ManualJournalRules.IsValidLine(new JournalAmounts((decimal)debit, (decimal)credit)));

    [Fact]
    public void The_difference_is_debits_minus_credits()
    {
        Assert.Equal(120m, ManualJournalRules.Difference([Shipping, Maintenance, Cash]));
        Assert.Equal(-1_720m, ManualJournalRules.Difference([Shipping, new JournalAmounts(0m, 4_920m)]));
    }

    [Fact]
    public void An_unbalanced_draft_can_not_be_posted()
        => Assert.Equal(JournalPostBlock.Unbalanced, ManualJournalRules.PostBlocker([Shipping, Maintenance, Cash]));

    [Fact]
    public void A_draft_needs_two_lines_to_be_posted()
    {
        Assert.Equal(JournalPostBlock.TooFewLines, ManualJournalRules.PostBlocker([Shipping]));
        Assert.Equal(JournalPostBlock.TooFewLines, ManualJournalRules.PostBlocker([]));
    }

    [Fact]
    public void A_balanced_draft_can_be_posted()
        => Assert.Equal(JournalPostBlock.None,
            ManualJournalRules.PostBlocker([Shipping, Maintenance, new JournalAmounts(0m, 5_040m)]));

    [Theory]
    [InlineData(JournalEntryStatus.Draft, false, false, false, JournalReverseBlock.Draft)]
    [InlineData(JournalEntryStatus.Posted, true, false, false, JournalReverseBlock.System)]
    [InlineData(JournalEntryStatus.Posted, false, true, false, JournalReverseBlock.IsReversal)]
    [InlineData(JournalEntryStatus.Posted, false, false, true, JournalReverseBlock.Reversed)]
    [InlineData(JournalEntryStatus.Posted, false, false, false, JournalReverseBlock.None)]
    [InlineData(JournalEntryStatus.Draft, true, true, true, JournalReverseBlock.Draft)]
    public void Only_a_posted_manual_entry_reversed_once_can_be_reversed(
        JournalEntryStatus status, bool isSystem, bool isReversal, bool isReversed, JournalReverseBlock expected)
        => Assert.Equal(expected, ManualJournalRules.ReverseBlocker(status, isSystem, isReversal, isReversed));

    [Theory]
    [InlineData(true, JournalSourceType.SalesInvoice, true, true)]
    [InlineData(true, JournalSourceType.OpeningStock, true, true)]
    [InlineData(true, JournalSourceType.OpeningBalance, false, false)]
    [InlineData(false, JournalSourceType.Manual, false, false)]
    [InlineData(true, null, true, false)]
    public void Only_the_opening_balances_entry_has_no_document_and_is_reversed_by_hand(
        bool isSystem, JournalSourceType? source, bool fromDocument, bool hasDocument)
    {
        Assert.Equal(fromDocument, ManualJournalRules.IsReversedFromDocument(isSystem, source));
        Assert.Equal(hasDocument, ManualJournalRules.HasDocument(source));
    }

    [Fact]
    public void Only_a_date_after_today_is_in_the_future()
    {
        var today = new DateOnly(2026, 10, 19);
        Assert.False(ManualJournalRules.IsFuture(today, today));
        Assert.False(ManualJournalRules.IsFuture(today.AddDays(-30), today));
        Assert.True(ManualJournalRules.IsFuture(today.AddDays(1), today));
    }
}
