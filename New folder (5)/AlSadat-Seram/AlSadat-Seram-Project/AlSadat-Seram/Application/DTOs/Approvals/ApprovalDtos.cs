using Application.CommonPagination;
using Application.DTOs.Notifications;
using Domain.Entities.Approvals;
using Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.DTOs.Approvals;

/// <summary>What a module sends to open a request (<c>IApprovalService.SubmitAsync</c>).</summary>
/// <param name="Type">What is asked for; it must have a registered handler.</param>
/// <param name="SubjectId">The module's row (invoice, leave…); null for types with no row.</param>
/// <param name="Reason">Why, as the requester typed it.</param>
/// <param name="Payload">Small JSON the type needs and has no table for.</param>
public sealed record ApprovalSubmission(ApprovalType Type, int? SubjectId, string Reason, string? Payload = null);

/// <summary>The request as a handler sees it.</summary>
/// <param name="Id">The request id.</param>
/// <param name="SubjectId">The module's row.</param>
/// <param name="Payload">The type's JSON, if any.</param>
/// <param name="Reason">The requester's reason.</param>
/// <param name="RequestedBy"><c>ApplicationUser.Id</c> of the requester; null when the system asked.</param>
/// <param name="Input">What the approver changed while approving, from the type's own endpoint; null from the approvals center.</param>
public sealed record ApprovalSubject(int Id, int? SubjectId, string? Payload, string Reason, string? RequestedBy, object? Input = null);

/// <summary>
/// One row of the approvals center, built by the type's handler when the list is read (D39), so
/// balances are current. Text is already in the request's language.
/// </summary>
/// <param name="Title">The bold line, e.g. «فاتورة بيع INV-1038 · مؤسسة النور · ٤٢٬٣٠٠ ج.م».</param>
/// <param name="Details">The grey line: what approving will do.</param>
/// <param name="BlockedReason">Why approve is disabled right now; null when it can be approved.</param>
/// <param name="Link">The page the card opens, e.g. the user of a password reset (D78); null = none.</param>
/// <param name="IsSensitive">Approving it deserves care (▲): a bulk approve names it before it goes ahead (D96).</param>
public sealed record ApprovalCard(
    string Title, string? Details = null, string? BlockedReason = null, ApprovalLink? Link = null, bool IsSensitive = false);

/// <summary>What a card links to (D78). The client maps <see cref="Kind"/> to its own route.</summary>
/// <param name="Kind">The kind of page.</param>
/// <param name="Id">That page's id, e.g. the user's id.</param>
/// <param name="Name">What that page is about, e.g. the user's name.</param>
public sealed record ApprovalLink(
    [property: JsonConverter(typeof(JsonStringEnumConverter<ApprovalLinkKind>))] ApprovalLinkKind Kind,
    string Id,
    string Name);

/// <summary>The pages an approval card can open. Only add members; the client maps each to a route.</summary>
public enum ApprovalLinkKind : byte
{
    /// <summary>A user's page (screen 11).</summary>
    User = 1,

    /// <summary>A purchase invoice's page (M6).</summary>
    PurchaseInvoice = 2,

    /// <summary>A purchase return's page (M6).</summary>
    PurchaseReturn = 3
}

/// <summary>
/// The text of the notification the deciders get for a new request, when the type has a better one
/// than the engine's «{requester} بعت طلب: {type}» (e.g. a password reset has no signed-in requester).
/// </summary>
/// <param name="MessageKey">The localization key.</param>
/// <param name="Args">Its arguments.</param>
public sealed record ApprovalNotificationText(string MessageKey, IReadOnlyList<NotificationArg> Args);

/// <summary>Which requests the approvals center lists (D95).</summary>
public enum ApprovalListView : byte
{
    /// <summary>«مستنية»: waiting for a decision, oldest first.</summary>
    Pending = 0,

    /// <summary>«اتردّ عليها»: approved or rejected, newest decision first.</summary>
    Decided = 1
}

/// <summary>Filters for the approvals center's list.</summary>
public sealed class ApprovalListQuery : PageRequest
{
    /// <summary>Waiting (the default) or already decided.</summary>
    [EnumDataType(typeof(ApprovalListView))]
    public ApprovalListView View { get; set; }

    /// <summary>One type only (the bulk-approve view).</summary>
    public ApprovalType? Type { get; set; }

    /// <summary>One tab of the screen.</summary>
    public ApprovalGroup? Group { get; set; }
}

/// <summary>
/// A request in the approvals center (screen 9). The <c>Decided…</c> fields and
/// <c>DecisionReason</c> are null while it waits; <c>BlockedReason</c> is null once it is decided.
/// </summary>
public sealed record ApprovalItemDto(
    int Id,
    ApprovalType Type,
    ApprovalGroup Group,
    int? SubjectId,
    string Title,
    string? Details,
    string? BlockedReason,
    string Reason,
    string? RequestedById,
    string? RequestedByName,
    DateTime RequestedAt,
    bool IsOverdue,
    ApprovalLink? Link,
    bool IsSensitive,
    ApprovalStatus Status,
    string? DecidedByName,
    DateTime? DecidedAt,
    string? DecisionReason);

/// <summary>One count on the screen's tabs.</summary>
public sealed record ApprovalCountDto(ApprovalType Type, ApprovalGroup Group, int Count);

/// <summary>The numbers of screen 9 and the top bar: what the user can decide.</summary>
/// <param name="Total">«مستني موافقتك».</param>
/// <param name="Overdue">Waiting longer than 24 hours.</param>
/// <param name="ByType">Every type the user decides, zero when nothing waits; the client sums them per tab.</param>
public sealed record ApprovalSummaryDto(int Total, int Overdue, IReadOnlyList<ApprovalCountDto> ByType);

/// <summary>One request with its decision, for its own page or the requester.</summary>
public sealed record ApprovalDetailsDto(
    int Id,
    ApprovalType Type,
    ApprovalGroup Group,
    ApprovalStatus Status,
    int? SubjectId,
    string Title,
    string? Details,
    string? BlockedReason,
    string Reason,
    string? RequestedById,
    string? RequestedByName,
    DateTime RequestedAt,
    string? DecidedById,
    string? DecidedByName,
    DateTime? DecidedAt,
    string? DecisionReason,
    ApprovalLink? Link);

/// <summary>Where a request stands after a decision.</summary>
public sealed record ApprovalDecisionDto(int Id, ApprovalStatus Status);

/// <summary>Body of <c>POST /api/approvals/{id}/reject</c>.</summary>
public sealed class RejectApprovalRequest
{
    /// <summary>Why it is rejected; it reaches the requester.</summary>
    [Required]
    [MaxLength(ApprovalRequest.ReasonMaxLength)]
    public string Reason { get; set; } = string.Empty;
}

/// <summary>Body of <c>POST /api/approvals/approve-bulk</c>: several requests of one type (D41).</summary>
public sealed class BulkApproveRequest
{
    /// <summary>The type every id must have.</summary>
    [Required]
    public ApprovalType? Type { get; set; }

    /// <summary>The requests to approve, up to <see cref="Common.ApprovalRules.BulkMax"/>.</summary>
    [Required]
    [MinLength(1)]
    [MaxLength(Common.ApprovalRules.BulkMax)]
    public List<int> Ids { get; set; } = [];
}

/// <summary>What happened to one request of a bulk approve.</summary>
/// <param name="Id">The request id.</param>
/// <param name="Succeeded">Approved.</param>
/// <param name="Code">The error code when it wasn't (D22).</param>
/// <param name="Message">The localized reason when it wasn't.</param>
public sealed record BulkApproveItemResult(int Id, bool Succeeded, string? Code, string? Message);
