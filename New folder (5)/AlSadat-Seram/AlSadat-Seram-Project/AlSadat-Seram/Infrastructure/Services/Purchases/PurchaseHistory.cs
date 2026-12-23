using Application.DTOs.FinanceDtos;
using Application.DTOs.Purchases;
using Domain.Entities.Approvals;
using Domain.Entities.Purchases;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace Infrastructure.Services.Purchases;

/// <summary>Who did what to a purchase document, and when.</summary>
internal sealed record PurchaseStamps(
    bool IsDraft, string? CreatedBy, DateTime CreatedAt, string? UpdatedBy, DateTime? UpdatedAt,
    string? ConfirmedBy, DateTime? ConfirmedAt, string? CancelledBy, DateTime? CancelledAt, string? CancelReason)
{
    public static PurchaseStamps Of(PurchaseInvoice i) => new(
        i.Status == PurchaseInvoiceStatus.Draft, i.CreatedBy, i.CreatedAt, i.UpdatedBy, i.UpdatedAt,
        i.ConfirmedBy, i.ConfirmedAt, i.CancelledBy, i.CancelledAt, i.CancelReason);

    public static PurchaseStamps Of(PurchaseReturn r) => new(
        r.Status == PurchaseReturnStatus.Draft, r.CreatedBy, r.CreatedAt, r.UpdatedBy, r.UpdatedAt,
        r.ConfirmedBy, r.ConfirmedAt, r.CancelledBy, r.CancelledAt, r.CancelReason);
}

/// <summary>The cancellation requests, timeline and entries of an invoice or a return, for their pages.</summary>
internal sealed class PurchaseHistory
{
    private const string JournalEntryKind = "JournalEntry";

    /// <summary>The waiting cancellation request, or null.</summary>
    public PurchaseCancelPendingDto? CancelPending { get; private init; }

    /// <summary>Everything that happened to it, oldest first.</summary>
    public required IReadOnlyList<PurchaseTimelineItemDto> Timeline { get; init; }

    /// <summary>Its journal entries, oldest first.</summary>
    public required IReadOnlyList<PurchaseEntryRefDto> Entries { get; init; }

    public static async Task<PurchaseHistory> LoadAsync(
        AppDbContext context, int id, PurchaseStamps stamps, ApprovalType cancelType, JournalSourceType source, CancellationToken cancellationToken)
    {
        var requests = await context.ApprovalRequests
            .AsNoTracking()
            .Where(a => a.Type == cancelType && a.SubjectId == id)
            .OrderBy(a => a.Id)
            .ToListAsync(cancellationToken);
        var userIds = new[] { stamps.CreatedBy, stamps.UpdatedBy, stamps.ConfirmedBy, stamps.CancelledBy }
            .Concat(requests.SelectMany(r => new[] { r.CreatedBy, r.DecidedBy }))
            .OfType<string>()
            .Distinct()
            .ToList();
        var names = await context.Users
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.FullName, cancellationToken);
        var entries = await context.journalEntries
            .AsNoTracking()
            .Where(e => e.SourceType == source && e.SourceId == id && e.EntryNumber != null)
            .OrderBy(e => e.Id)
            .Select(e => new { e.Id, e.EntryNumber, e.EntryDate, e.Desc })
            .ToListAsync(cancellationToken);

        return new PurchaseHistory
        {
            CancelPending = requests.Find(r => r.Status == ApprovalStatus.Pending) is { } pending
                ? new PurchaseCancelPendingDto(pending.Id, pending.Reason, Name(names, pending.CreatedBy), Utc(pending.CreatedAt))
                : null,
            Timeline = TimelineOf(stamps, requests, names),
            Entries = entries.ConvertAll(e => new PurchaseEntryRefDto(e.EntryNumber!, DateOnly.FromDateTime(e.EntryDate), e.Desc ?? string.Empty,
                new JournalLinkDto(JournalEntryKind, e.Id.ToString(CultureInfo.InvariantCulture))))
        };
    }

    /// <summary>A stored UTC time, marked as such for the client.</summary>
    public static DateTime Utc(DateTime time) => DateTime.SpecifyKind(time, DateTimeKind.Utc);

    private static List<PurchaseTimelineItemDto> TimelineOf(PurchaseStamps stamps, List<ApprovalRequest> requests, Dictionary<string, string> names)
    {
        var items = new List<PurchaseTimelineItemDto> { new("Created", Utc(stamps.CreatedAt), Name(names, stamps.CreatedBy), null) };
        // Confirming and cancelling also touch UpdatedAt, so it means an edit only while it is a draft.
        if (stamps is { IsDraft: true, UpdatedAt: { } editedAt })
            items.Add(new PurchaseTimelineItemDto("Edited", Utc(editedAt), Name(names, stamps.UpdatedBy), null));
        if (stamps.ConfirmedAt is { } confirmedAt)
            items.Add(new PurchaseTimelineItemDto("Confirmed", Utc(confirmedAt), Name(names, stamps.ConfirmedBy), null));
        foreach (var request in requests.Where(r => r.Status != ApprovalStatus.Withdrawn))
        {
            items.Add(new PurchaseTimelineItemDto("CancelRequested", Utc(request.CreatedAt), Name(names, request.CreatedBy), request.Reason));
            if (request is { Status: ApprovalStatus.Rejected, DecidedAt: { } decidedAt })
                items.Add(new PurchaseTimelineItemDto("CancelRejected", Utc(decidedAt), Name(names, request.DecidedBy), request.DecisionReason));
        }
        if (stamps.CancelledAt is { } cancelledAt)
            items.Add(new PurchaseTimelineItemDto("Cancelled", Utc(cancelledAt), Name(names, stamps.CancelledBy), stamps.CancelReason));
        return [.. items.OrderBy(i => i.At)];
    }

    private static string? Name(Dictionary<string, string> names, string? id) => id is null ? null : names.GetValueOrDefault(id);
}
