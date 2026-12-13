namespace Domain.Enums;

/// <summary>
/// Where a journal entry stands (M3 §1.4). Stored as <c>tinyint</c>: never renumber a member.
/// Only posted lines count in balances, statements and reports.
/// </summary>
public enum JournalEntryStatus : byte
{
    /// <summary>A manual entry still being written: no number yet, editable and deletable, may be unbalanced.</summary>
    Draft = 1,

    /// <summary>Balanced, numbered (<c>JE-</c>) and final: never edited or deleted, only reversed (D36).</summary>
    Posted = 2
}
