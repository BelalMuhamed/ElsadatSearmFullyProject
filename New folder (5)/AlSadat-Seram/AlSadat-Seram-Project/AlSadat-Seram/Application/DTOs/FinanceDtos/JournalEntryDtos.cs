using Application.Common;
using Application.CommonPagination;
using Domain.Entities.Finance;
using Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.DTOs.FinanceDtos;

/// <summary>The journal list filters (contract M3 §2.3); all optional, all in the URL (D58).</summary>
public class JournalEntryFilters : PageRequest
{
    /// <summary>Longest search text.</summary>
    public const int SearchMaxLength = 100;

    /// <summary>First entry date included.</summary>
    public DateOnly? From { get; set; }

    /// <summary>Last entry date included.</summary>
    public DateOnly? To { get; set; }

    /// <summary><c>Draft</c> or <c>Posted</c>.</summary>
    public JournalEntryStatus? Status { get; set; }

    /// <summary><c>Manual</c> or any document kind.</summary>
    public JournalSourceType? Source { get; set; }

    /// <summary>The kind of a manual entry.</summary>
    public ManualJournalType? ManualType { get; set; }

    /// <summary>Entries with at least one line on this account.</summary>
    public int? AccountId { get; set; }

    /// <summary>Part of the number, the statement or the reference.</summary>
    [StringLength(SearchMaxLength, ErrorMessage = "Common.TooLong")]
    public string? Search { get; set; }
}

/// <summary>Another entry, by id and number.</summary>
public sealed record JournalEntryRefDto(int Id, string? EntryNumber);

/// <summary>The document an entry opens (D78): the frontend maps <see cref="Kind"/> to its route.</summary>
public sealed record JournalLinkDto(string Kind, string Id);

/// <summary>One row of the journal list.</summary>
public sealed record JournalEntryListItemDto(
    int Id,
    string? EntryNumber,
    DateOnly EntryDate,
    string Status,
    string? Source,
    string? SourceName,
    string? ManualType,
    string? ManualTypeName,
    string Description,
    string? ReferenceNo,
    decimal Total,
    bool IsBalanced,
    string? CreatedByName,
    string? PostedByName,
    DateTime? PostedAt,
    JournalEntryRefDto? ReversedBy,
    JournalEntryRefDto? ReversalOf,
    JournalLinkDto? Link);

/// <summary>One line of an entry.</summary>
public sealed record JournalEntryLineDto(
    int Id, int AccountId, string AccountCode, string AccountName, string? Description, decimal Debit, decimal Credit);

/// <summary>Screen 38: a draft opens for editing, a posted or system entry read-only.</summary>
public sealed record JournalEntryDetailDto(
    int Id,
    string? EntryNumber,
    DateOnly EntryDate,
    string Status,
    string? Source,
    string? ManualType,
    string? ReferenceNo,
    string Description,
    IReadOnlyList<JournalEntryLineDto> Lines,
    decimal TotalDebit,
    decimal TotalCredit,
    decimal Difference,
    bool CanEdit,
    bool CanPost,
    string? PostBlockedReason,
    bool CanReverse,
    string? ReverseBlockedReason,
    JournalEntryRefDto? ReversedBy,
    JournalEntryRefDto? ReversalOf,
    JournalLinkDto? Link,
    string? CreatedByName,
    DateTime CreatedAt,
    string? PostedByName,
    DateTime? PostedAt,
    string RowVersion);

/// <summary>One line of a manual entry being saved.</summary>
public sealed class JournalLineRequest
{
    /// <summary>A leaf, active account.</summary>
    [Required(ErrorMessage = "Common.Required")]
    public int? AccountId { get; set; }

    /// <summary>The line's own note.</summary>
    [StringLength(JournalEntryDetails.DescriptionMaxLength, ErrorMessage = "Common.TooLong")]
    public string? Description { get; set; }

    /// <summary>Debit amount; zero on a credit line.</summary>
    public decimal Debit { get; set; }

    /// <summary>Credit amount; zero on a debit line.</summary>
    public decimal Credit { get; set; }
}

/// <summary>A new manual entry (screen 38): a draft, or saved and posted in one transaction.</summary>
public class SaveJournalEntryRequest
{
    /// <summary>The accounting date; not in the future.</summary>
    [Required(ErrorMessage = "Common.Required")]
    public DateOnly? EntryDate { get; set; }

    /// <summary>The kind of the entry.</summary>
    [Required(ErrorMessage = "Common.Required")]
    [JsonConverter(typeof(JsonStringEnumConverter<ManualJournalType>))]
    public ManualJournalType? ManualType { get; set; }

    /// <summary>An optional outside reference, e.g. <c>BILL-7712</c>.</summary>
    [StringLength(JournalEntries.ReferenceNoMaxLength, ErrorMessage = "Common.TooLong")]
    public string? ReferenceNo { get; set; }

    /// <summary>The statement (البيان).</summary>
    [Required(ErrorMessage = "Common.Required")]
    [StringLength(JournalEntries.DescriptionMaxLength, ErrorMessage = "Common.TooLong")]
    public string Description { get; set; } = string.Empty;

    /// <summary>The lines; a draft may be unbalanced.</summary>
    [Required(ErrorMessage = "Common.Required")]
    [MaxLength(ManualJournalRules.MaxLines, ErrorMessage = "Common.TooLong")]
    public List<JournalLineRequest> Lines { get; set; } = [];

    /// <summary>True = post it now (needs the post permission too).</summary>
    public bool Post { get; set; }
}

/// <summary>A draft's new content; its lines are replaced as a whole.</summary>
public sealed class UpdateJournalEntryRequest : SaveJournalEntryRequest
{
    /// <summary>The version the user opened (D33).</summary>
    [Required(ErrorMessage = "Common.Required")]
    public string RowVersion { get; set; } = string.Empty;
}

/// <summary>Posts a draft as it was opened.</summary>
public sealed class PostJournalEntryRequest
{
    /// <summary>The version the user opened (D33).</summary>
    [Required(ErrorMessage = "Common.Required")]
    public string RowVersion { get; set; } = string.Empty;
}

/// <summary>Reverses a posted manual entry (D110).</summary>
public sealed class ReverseJournalEntryRequest
{
    /// <summary>Why; goes into the reversal's statement and the change log.</summary>
    [Required(ErrorMessage = "Common.Required")]
    [StringLength(ManualJournalRules.ReasonMaxLength, ErrorMessage = "Common.TooLong")]
    public string Reason { get; set; } = string.Empty;
}

/// <summary>The entry that was saved, posted or written as a reversal.</summary>
public sealed record SavedJournalEntryDto(int Id, string? EntryNumber);
