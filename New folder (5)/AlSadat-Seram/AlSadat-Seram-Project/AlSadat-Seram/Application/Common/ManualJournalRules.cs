using Domain.Enums;

namespace Application.Common;

/// <summary>Why a draft can't be posted yet (contract M3 §1.4).</summary>
public enum JournalPostBlock
{
    /// <summary>It can be posted.</summary>
    None,

    /// <summary>Fewer than two lines.</summary>
    TooFewLines,

    /// <summary>Debits differ from credits.</summary>
    Unbalanced
}

/// <summary>Why an entry can't be reversed from screen 38 (contract M3 §1.4, D110).</summary>
public enum JournalReverseBlock
{
    /// <summary>It can be reversed.</summary>
    None,

    /// <summary>Still a draft: it is edited or deleted instead.</summary>
    Draft,

    /// <summary>A system entry: reversed from its document.</summary>
    System,

    /// <summary>A reversal entry is never reversed again.</summary>
    IsReversal,

    /// <summary>Already reversed once.</summary>
    Reversed
}

/// <summary>One line's amounts, for the rules.</summary>
/// <param name="Debit">Debit amount.</param>
/// <param name="Credit">Credit amount.</param>
public readonly record struct JournalAmounts(decimal Debit, decimal Credit);

/// <summary>
/// The rules of a manual entry (screen 38, contract M3 §1.4, §2.3), pure so they are unit-tested
/// without a database. The engine's own shape rules are in <see cref="JournalDraftRules"/>.
/// </summary>
public static class ManualJournalRules
{
    /// <summary>Most lines one entry may have.</summary>
    public const int MaxLines = 200;

    /// <summary>Longest reversal reason.</summary>
    public const int ReasonMaxLength = 200;

    /// <summary>True when the line has one amount above zero on one side, at most two decimals.</summary>
    /// <param name="line">The line's amounts.</param>
    public static bool IsValidLine(JournalAmounts line)
        => line.Debit >= 0 && line.Credit >= 0
            && (line.Debit > 0) != (line.Credit > 0)
            && HasCents(line.Debit) && HasCents(line.Credit);

    /// <summary>Debits minus credits: above zero = debits are higher.</summary>
    /// <param name="lines">The entry's lines.</param>
    public static decimal Difference(IEnumerable<JournalAmounts> lines)
        => lines.Sum(l => l.Debit - l.Credit);

    /// <summary>What stops a draft whose lines are each valid from being posted.</summary>
    /// <param name="lines">The draft's lines.</param>
    public static JournalPostBlock PostBlocker(IReadOnlyCollection<JournalAmounts> lines)
    {
        if (lines.Count < JournalDraftRules.MinLines)
            return JournalPostBlock.TooFewLines;
        return Difference(lines) != 0 ? JournalPostBlock.Unbalanced : JournalPostBlock.None;
    }

    /// <summary>What stops an entry from being reversed by hand; the first reason wins.</summary>
    /// <param name="status">The entry's status.</param>
    /// <param name="isFromDocument">A document wrote it: <see cref="IsReversedFromDocument"/>.</param>
    /// <param name="isReversal">It reverses another entry.</param>
    /// <param name="isReversed">Another entry reverses it.</param>
    public static JournalReverseBlock ReverseBlocker(
        JournalEntryStatus status, bool isFromDocument, bool isReversal, bool isReversed)
    {
        if (status != JournalEntryStatus.Posted)
            return JournalReverseBlock.Draft;
        if (isFromDocument)
            return JournalReverseBlock.System;
        if (isReversal)
            return JournalReverseBlock.IsReversal;
        return isReversed ? JournalReverseBlock.Reversed : JournalReverseBlock.None;
    }

    /// <summary>
    /// True when the entry is reversed by cancelling its document (D110). The opening-balances entry has none,
    /// so it is reversed from the journal like a manual one (D158).
    /// </summary>
    /// <param name="isSystemGenerated">The system wrote it.</param>
    /// <param name="source">Where it came from.</param>
    public static bool IsReversedFromDocument(bool isSystemGenerated, JournalSourceType? source)
        => isSystemGenerated && source != JournalSourceType.OpeningBalance;

    /// <summary>True when there is a document to open from the entry.</summary>
    /// <param name="source">Where it came from.</param>
    public static bool HasDocument(JournalSourceType? source)
        => source is not (null or JournalSourceType.Manual or JournalSourceType.OpeningBalance);

    /// <summary>True when <paramref name="entryDate"/> is after <paramref name="today"/> (company dates).</summary>
    /// <param name="entryDate">The entry's accounting date.</param>
    /// <param name="today">Today in the company's time zone.</param>
    public static bool IsFuture(DateOnly entryDate, DateOnly today) => entryDate > today;

    private static bool HasCents(decimal amount)
        => decimal.Round(amount, JournalDraftRules.AmountDecimals) == amount;
}
