using Application.CommonPagination;
using Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.DTOs.Loyalty;

/// <summary>The points tab's period, reason and page (contract M5 §2.1): no dates = this month up to today.</summary>
public sealed class LoyaltyPointsQuery : PageRequest
{
    /// <summary>First day included; default the first day of this month.</summary>
    public DateOnly? From { get; set; }

    /// <summary>Last day included; default today.</summary>
    public DateOnly? To { get; set; }

    [EnumDataType(typeof(LoyaltyReason), ErrorMessage = "Common.InvalidValue")]
    public LoyaltyReason? Reason { get; set; }
}

/// <summary>The document a points entry opens; the frontend maps <paramref name="Kind"/> to its route.</summary>
public sealed record LoyaltyLinkDto(string Kind, string Id);

/// <summary>One line of the points tab.</summary>
/// <param name="Date">When it was settled (UTC); when it was written while still pending.</param>
/// <param name="Link">Null when it came from no document (an opening balance).</param>
/// <param name="CounterpartName">The other side of a transfer.</param>
/// <param name="BalanceAfter">Null unless posted.</param>
public sealed record LoyaltyPointsEntryDto(
    long Id,
    DateTime Date,
    [property: JsonConverter(typeof(JsonStringEnumConverter<LoyaltyReason>))] LoyaltyReason Reason,
    string ReasonName,
    string SourceNumber,
    LoyaltyLinkDto? Link,
    string? CounterpartName,
    string? Note,
    int Points,
    [property: JsonConverter(typeof(JsonStringEnumConverter<LoyaltyEntryStatus>))] LoyaltyEntryStatus Status,
    int? BalanceAfter);

/// <summary>A customer's or a plumber's points.</summary>
/// <param name="Points">The balance now, whatever the period.</param>
/// <param name="FromInvoices">What invoices gave in the period, less what cancelled ones took back; the reason filter doesn't change it.</param>
/// <param name="Entries">Pending ones first, then the newest.</param>
public sealed record LoyaltyPointsDto(int Points, int FromInvoices, PagedResult<LoyaltyPointsEntryDto> Entries);
