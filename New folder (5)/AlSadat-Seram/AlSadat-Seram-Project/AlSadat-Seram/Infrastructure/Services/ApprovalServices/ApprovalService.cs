using Application.Common;
using Application.CommonPagination;
using Application.DTOs.Approvals;
using Application.Services.contract.Approvals;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.LocalizationService;
using Application.DTOs.Notifications;
using Application.Services.contract.Notifications;
using Domain.Common;
using Domain.Entities.Approvals;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Infrastructure.Services.ApprovalServices;

/// <summary>
/// The approvals engine (F7, D4, D39–D42). Every decision runs in its own transaction: the request
/// is claimed first (its <c>RowVersion</c> makes a second decider fail with 409), then the type's
/// handler does its work, and both commit together or not at all. Notifications (F8) go out in the
/// same transaction: a new request to whoever can decide it, a decision to the requester.
/// </summary>
public sealed class ApprovalService : IApprovalService
{
    private const int UniqueIndexViolation = 2601;
    private const int UniqueConstraintViolation = 2627;

    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly ILocalizationService _localization;
    private readonly TimeProvider _clock;
    private readonly INotificationPublisher _notifications;
    private readonly IReadOnlyDictionary<ApprovalType, IApprovalHandler> _handlers;

    public ApprovalService(
        AppDbContext context,
        IEnumerable<IApprovalHandler> handlers,
        ICurrentUserService currentUser,
        ILocalizationService localization,
        TimeProvider clock,
        INotificationPublisher notifications)
    {
        _context = context;
        _currentUser = currentUser;
        _localization = localization;
        _clock = clock;
        _notifications = notifications;

        var byType = new Dictionary<ApprovalType, IApprovalHandler>();
        foreach (var handler in handlers)
        {
            if (!byType.TryAdd(handler.Type, handler))
                throw new InvalidOperationException($"Two approval handlers are registered for {handler.Type}.");
        }
        _handlers = byType;
    }

    /// <inheritdoc />
    public async Task<Result<ApprovalDecisionDto>> SubmitAsync(ApprovalSubmission submission, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(submission);
        if (!_handlers.TryGetValue(submission.Type, out var handler))
            throw new InvalidOperationException($"No approval handler is registered for {submission.Type}.");
        if (submission.Payload?.Length > ApprovalRequest.PayloadMaxLength)
            throw new ArgumentException($"The payload is longer than {ApprovalRequest.PayloadMaxLength} characters.", nameof(submission));

        var reason = ApprovalRules.NormalizeReason(submission.Reason);
        if (reason is null)
            return Result<ApprovalDecisionDto>.FailureKey(ApprovalErrorCodes.ReasonRequired);

        var check = await handler.ValidateSubmitAsync(submission, cancellationToken);
        if (!check.IsSuccess)
            return FailureFrom(check);

        if (submission.SubjectId is { } subjectId && await _context.ApprovalRequests.AnyAsync(
                r => r.Type == submission.Type && r.SubjectId == subjectId && r.Status == ApprovalStatus.Pending,
                cancellationToken))
            return Result<ApprovalDecisionDto>.FailureKey(ApprovalErrorCodes.AlreadyPending, HttpStatusCode.Conflict);

        var request = new ApprovalRequest
        {
            Type = submission.Type,
            SubjectId = submission.SubjectId,
            Payload = submission.Payload,
            Reason = reason,
            Status = ApprovalStatus.Pending
        };
        _context.ApprovalRequests.Add(request);

        // The request and its notifications are saved together: inside the module's transaction when
        // it has one, otherwise in one of our own.
        await using var ownTransaction = _context.Database.CurrentTransaction is null
            ? await _context.Database.BeginTransactionAsync(cancellationToken)
            : null;
        try
        {
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (IsUniqueViolation(ex))
            {
                // Two requests for the same subject at the same moment: the index keeps one.
                _context.Entry(request).State = EntityState.Detached;
                if (ownTransaction is not null)
                    await ownTransaction.RollbackAsync(CancellationToken.None);
                return Result<ApprovalDecisionDto>.FailureKey(ApprovalErrorCodes.AlreadyPending, HttpStatusCode.Conflict);
            }

            await NotifyDecidersAsync(request, handler, cancellationToken);
            if (ownTransaction is not null)
                await ownTransaction.CommitAsync(cancellationToken);
        }
        catch
        {
            if (ownTransaction is not null)
                await ownTransaction.RollbackAsync(CancellationToken.None);
            throw;
        }

        return Result<ApprovalDecisionDto>.SuccessKey(
            ApprovalErrorCodes.Submitted, new ApprovalDecisionDto(request.Id, request.Status), HttpStatusCode.Created);
    }

    /// <inheritdoc />
    public async Task<Result<PagedResult<ApprovalItemDto>>> ListAsync(ApprovalListQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var types = _handlers.Keys
            .Where(t => query.Type is null || t == query.Type)
            .Where(t => query.Group is null || ApprovalTypes.GroupOf(t) == query.Group)
            .ToList();
        if (types.Count == 0)
            return Result<PagedResult<ApprovalItemDto>>.Success(new PagedResult<ApprovalItemDto>([], 0, query.Page, query.PageSize));

        var ordered = query.View == ApprovalListView.Decided
            ? Decided().Where(r => types.Contains(r.Type)).OrderByDescending(r => r.DecidedAt).ThenByDescending(r => r.Id)
            : Pending().Where(r => types.Contains(r.Type)).OrderBy(r => r.CreatedAt).ThenBy(r => r.Id);
        var page = await ordered
            .Select(r => new ListRow(
                new RequestRow(
                    r.Id, r.Type, r.SubjectId, r.Payload, r.Reason, r.CreatedBy,
                    _context.Users.Where(u => u.Id == r.CreatedBy).Select(u => u.FullName).FirstOrDefault(),
                    r.CreatedAt),
                r.Status,
                _context.Users.Where(u => u.Id == r.DecidedBy).Select(u => u.FullName).FirstOrDefault(),
                r.DecidedAt,
                r.DecisionReason))
            .ToPagedResultAsync(query, cancellationToken);

        var cards = await DescribeAsync([.. page.Items.Select(i => i.Request)], cancellationToken);
        var now = _clock.GetUtcNow().UtcDateTime;
        var items = page.Items
            .Select(item =>
            {
                var r = item.Request;
                var card = cards[r.Id];
                var pending = item.Status == ApprovalStatus.Pending;
                return new ApprovalItemDto(
                    r.Id, r.Type, ApprovalTypes.GroupOf(r.Type), r.SubjectId,
                    card.Title, card.Details, pending ? card.BlockedReason : null,
                    r.Reason, r.RequestedBy, r.RequestedByName, AsUtc(r.RequestedAt),
                    pending && ApprovalRules.IsOverdue(r.RequestedAt, now), card.Link, card.IsSensitive,
                    item.Status, item.DecidedByName, AsUtc(item.DecidedAt), item.DecisionReason);
            })
            .ToList();

        return Result<PagedResult<ApprovalItemDto>>.Success(
            new PagedResult<ApprovalItemDto>(items, page.TotalCount, page.Page, page.PageSize));
    }

    /// <inheritdoc />
    public async Task<Result<ApprovalSummaryDto>> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        // A type is listed when its permission is held, or once the user has had a request of it to decide.
        var held = AllowedTypes();
        var others = OtherDecidable() is null
            ? []
            : await Visible().Where(r => !held.Contains(r.Type)).Select(r => r.Type).Distinct().ToListAsync(cancellationToken);
        var types = held.Concat(others).ToList();
        if (types.Count == 0)
            return Result<ApprovalSummaryDto>.Success(new ApprovalSummaryDto(0, 0, []));

        var overdueBefore = _clock.GetUtcNow().UtcDateTime - ApprovalRules.OverdueAfter;
        var counts = await Pending()
            .GroupBy(r => r.Type)
            .Select(g => new { Type = g.Key, Count = g.Count(), Overdue = g.Count(r => r.CreatedAt < overdueBefore) })
            .ToListAsync(cancellationToken);

        var byType = types
            .Order()
            .Select(t => new ApprovalCountDto(t, ApprovalTypes.GroupOf(t), counts.FirstOrDefault(c => c.Type == t)?.Count ?? 0))
            .ToList();

        return Result<ApprovalSummaryDto>.Success(
            new ApprovalSummaryDto(counts.Sum(c => c.Count), counts.Sum(c => c.Overdue), byType));
    }

    /// <inheritdoc />
    public async Task<Result<ApprovalDetailsDto>> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.RequireUserId();
        var row = await _context.ApprovalRequests
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new
            {
                Request = new RequestRow(
                    r.Id, r.Type, r.SubjectId, r.Payload, r.Reason, r.CreatedBy,
                    _context.Users.Where(u => u.Id == r.CreatedBy).Select(u => u.FullName).FirstOrDefault(),
                    r.CreatedAt),
                r.Status,
                r.DecidedBy,
                DecidedByName = _context.Users.Where(u => u.Id == r.DecidedBy).Select(u => u.FullName).FirstOrDefault(),
                r.DecidedAt,
                r.DecisionReason
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (row is null || (row.Request.RequestedBy != userId && !await IsVisibleAsync(id, cancellationToken)))
            return Result<ApprovalDetailsDto>.FailureKey(ApprovalErrorCodes.NotFound, HttpStatusCode.NotFound);

        var r = row.Request;
        var card = (await DescribeAsync([r], cancellationToken))[r.Id];
        return Result<ApprovalDetailsDto>.Success(new ApprovalDetailsDto(
            r.Id, r.Type, ApprovalTypes.GroupOf(r.Type), row.Status, r.SubjectId,
            card.Title, card.Details, card.BlockedReason,
            r.Reason, r.RequestedBy, r.RequestedByName, AsUtc(r.RequestedAt),
            row.DecidedBy, row.DecidedByName, AsUtc(row.DecidedAt), row.DecisionReason, card.Link));
    }

    /// <inheritdoc />
    public Task<Result<ApprovalDecisionDto>> ApproveAsync(int id, CancellationToken cancellationToken = default)
        => DecideAsync(id, expectedType: null, ApprovalStatus.Approved, decisionReason: null, cancellationToken);

    /// <inheritdoc />
    public Task<Result<ApprovalDecisionDto>> ApproveWithAsync(int id, ApprovalType type, object input, CancellationToken cancellationToken = default)
        => DecideAsync(id, type, ApprovalStatus.Approved, decisionReason: null, cancellationToken, input);

    /// <inheritdoc />
    public async Task<Result<ApprovalDecisionDto>> RejectAsync(int id, string reason, CancellationToken cancellationToken = default)
    {
        var normalized = ApprovalRules.NormalizeReason(reason);
        if (normalized is null)
            return Result<ApprovalDecisionDto>.FailureKey(ApprovalErrorCodes.ReasonRequired);

        return await DecideAsync(id, expectedType: null, ApprovalStatus.Rejected, normalized, cancellationToken);
    }

    /// <inheritdoc />
    public Task<Result<ApprovalDecisionDto>> WithdrawAsync(int id, CancellationToken cancellationToken = default)
        => DecideAsync(id, expectedType: null, ApprovalStatus.Withdrawn, decisionReason: null, cancellationToken);

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<BulkApproveItemResult>>> ApproveBulkAsync(
        ApprovalType type, IReadOnlyList<int> ids, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);
        // Without the type's permission each request is checked on its own below.
        if (!AllowedTypes().Contains(type) && !await Visible().AnyAsync(r => r.Type == type, cancellationToken))
            return Result<IReadOnlyList<BulkApproveItemResult>>.FailureKey(ApprovalErrorCodes.NotAllowed, HttpStatusCode.Forbidden);

        var results = new List<BulkApproveItemResult>();
        foreach (var id in ids.Distinct())
        {
            // Each request on its own (D41): one that fails doesn't undo or stop the others.
            var result = await DecideAsync(id, type, ApprovalStatus.Approved, decisionReason: null, cancellationToken);
            results.Add(result.IsSuccess
                ? new BulkApproveItemResult(id, true, null, null)
                : new BulkApproveItemResult(id, false, result.Code, MessageOf(result)));
        }

        return Result<IReadOnlyList<BulkApproveItemResult>>.Success(results);
    }

    /// <inheritdoc />
    public async Task<IReadOnlySet<int>> DecidableAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);
        if (ids.Count == 0)
            return new HashSet<int>();

        var wanted = ids.Distinct().ToList();
        var decidable = await Pending()
            .Where(r => wanted.Contains(r.Id))
            .Select(r => r.Id)
            .ToListAsync(cancellationToken);
        return decidable.ToHashSet();
    }

    /// <summary>
    /// Approves, rejects or withdraws one request in its own transaction. The request is saved
    /// first, so a second decider fails on its <c>RowVersion</c> before any handler work runs twice.
    /// </summary>
    private async Task<Result<ApprovalDecisionDto>> DecideAsync(
        int id, ApprovalType? expectedType, ApprovalStatus outcome, string? decisionReason, CancellationToken cancellationToken,
        object? input = null)
    {
        var userId = _currentUser.RequireUserId();
        var request = await _context.ApprovalRequests.SingleOrDefaultAsync(r => r.Id == id, cancellationToken);

        var refusal = Refusal(request, userId, expectedType, outcome, await IsVisibleAsync(id, cancellationToken));
        if (refusal is not null)
            return refusal;

        var handler = _handlers[request!.Type];
        var subject = SubjectOf(request) with { Input = input };

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            request.Status = outcome;
            request.DecidedBy = userId;
            request.DecidedAt = _clock.GetUtcNow().UtcDateTime;
            request.DecisionReason = decisionReason;
            await _context.SaveChangesAsync(cancellationToken);

            if (outcome == ApprovalStatus.Approved)
            {
                var work = await handler.ApproveAsync(subject, cancellationToken);
                if (!work.IsSuccess)
                {
                    await DiscardAsync(transaction);
                    return FailureFrom(work);
                }
            }
            else
            {
                await handler.ReleaseAsync(subject, outcome, cancellationToken);
            }

            await NotifyRequesterAsync(request, userId, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex) when (ex.Entries.Any(e => e.Entity is ApprovalRequest))
        {
            await DiscardAsync(transaction);
            return Result<ApprovalDecisionDto>.FailureKey(ApprovalErrorCodes.AlreadyDecided, HttpStatusCode.Conflict);
        }
        catch
        {
            await DiscardAsync(transaction);
            throw;
        }

        var messageKey = outcome switch
        {
            ApprovalStatus.Approved => ApprovalErrorCodes.Approved,
            ApprovalStatus.Rejected => ApprovalErrorCodes.Rejected,
            _ => ApprovalErrorCodes.Withdrawn
        };
        return Result<ApprovalDecisionDto>.SuccessKey(messageKey, new ApprovalDecisionDto(request.Id, request.Status));
    }

    /// <summary>Why the current user can't take this decision now, or null when they can.</summary>
    private Result<ApprovalDecisionDto>? Refusal(ApprovalRequest? request, string userId, ApprovalType? expectedType, ApprovalStatus outcome, bool canSee)
    {
        if (request is null)
            return Result<ApprovalDecisionDto>.FailureKey(ApprovalErrorCodes.NotFound, HttpStatusCode.NotFound);

        var isRequester = string.Equals(request.CreatedBy, userId, StringComparison.Ordinal);

        if (outcome == ApprovalStatus.Withdrawn)
        {
            if (!isRequester)
                return canSee
                    ? Result<ApprovalDecisionDto>.FailureKey(ApprovalErrorCodes.NotRequester, HttpStatusCode.Forbidden)
                    : Result<ApprovalDecisionDto>.FailureKey(ApprovalErrorCodes.NotFound, HttpStatusCode.NotFound);
        }
        else
        {
            if (!canSee)
                return Result<ApprovalDecisionDto>.FailureKey(ApprovalErrorCodes.NotFound, HttpStatusCode.NotFound);
            if (expectedType is { } type && request.Type != type)
                return Result<ApprovalDecisionDto>.FailureKey(ApprovalErrorCodes.TypeMismatch);
            if (!ApprovalRules.CanDecide(request.CreatedBy, userId, _currentUser.IsSuperAdmin))
                return Result<ApprovalDecisionDto>.FailureKey(ApprovalErrorCodes.OwnRequest, HttpStatusCode.Forbidden);
        }

        return request.Status == ApprovalStatus.Pending
            ? null
            : Result<ApprovalDecisionDto>.FailureKey(ApprovalErrorCodes.AlreadyDecided, HttpStatusCode.Conflict);
    }

    /// <summary>A new request reaches everyone who can decide its type, except the requester (F8).</summary>
    private async Task NotifyDecidersAsync(ApprovalRequest request, IApprovalHandler handler, CancellationToken cancellationToken)
    {
        var text = await handler.SubmittedNotificationAsync(SubjectOf(request), cancellationToken)
            ?? new ApprovalNotificationText(
                NotificationErrorCodes.ApprovalRequested,
                [await NameArgAsync(request.CreatedBy, cancellationToken), NotificationArg.Localized(NotificationErrorCodes.ApprovalTypeKey(request.Type))]);
        var message = new NotificationMessage(
            NotificationType.ApprovalRequested,
            text.MessageKey,
            text.Args,
            NotificationLinks.ApprovalRequest,
            request.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
            request.Id);

        var others = (await handler.OtherDecidersAsync(SubjectOf(request), cancellationToken))
            .Where(id => id != request.CreatedBy)
            .ToList();
        if (others.Count > 0)
            await _notifications.PublishAsync(message, others, cancellationToken);

        // Each decider once, whichever way they decide it.
        List<string> except = request.CreatedBy is { } requesterId ? [requesterId, .. others] : others;
        await _notifications.PublishToPermissionAsync(message, handler.DecidePermission, except, cancellationToken);
    }

    /// <summary>The requester hears the decision, with the rejection reason; withdrawing or deciding your own request sends nothing.</summary>
    private async Task NotifyRequesterAsync(ApprovalRequest request, string deciderId, CancellationToken cancellationToken)
    {
        if (request.CreatedBy is not { } requesterId || requesterId == deciderId || request.Status == ApprovalStatus.Withdrawn)
            return;

        var decider = await NameArgAsync(deciderId, cancellationToken);
        var type = NotificationArg.Localized(NotificationErrorCodes.ApprovalTypeKey(request.Type));
        var message = request.Status == ApprovalStatus.Approved
            ? new NotificationMessage(NotificationType.ApprovalDecided, NotificationErrorCodes.ApprovalApproved, [decider, type],
                NotificationLinks.ApprovalRequest, request.Id.ToString(System.Globalization.CultureInfo.InvariantCulture))
            : new NotificationMessage(NotificationType.ApprovalDecided, NotificationErrorCodes.ApprovalRejected,
                [decider, type, NotificationArg.Of(request.DecisionReason ?? string.Empty)],
                NotificationLinks.ApprovalRequest, request.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));

        await _notifications.PublishAsync(message, [requesterId], cancellationToken);
    }

    /// <summary>A user's name as a notification argument, or «حد» when there is none.</summary>
    private async Task<NotificationArg> NameArgAsync(string? userId, CancellationToken cancellationToken)
    {
        var name = userId is null
            ? null
            : await _context.Users.Where(u => u.Id == userId).Select(u => u.FullName).FirstOrDefaultAsync(cancellationToken);
        return name is null ? NotificationArg.Localized(NotificationErrorCodes.Someone) : NotificationArg.Of(name);
    }

    /// <summary>Rolls back and forgets every tracked change, so the next request in a bulk starts clean.</summary>
    private async Task DiscardAsync(Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction)
    {
        await transaction.RollbackAsync(CancellationToken.None);
        _context.ChangeTracker.Clear();
    }

    /// <summary>
    /// The types the current user decides: those whose handler's permission they hold (read per
    /// request from the cache, D3), or all of them for <c>super_admin</c>.
    /// </summary>
    private List<ApprovalType> AllowedTypes()
    {
        return _handlers.Values
            .Where(h => _currentUser.HasPermission(h.DecidePermission))
            .Select(h => h.Type)
            .ToList();
    }

    /// <summary>The requests the current user decides without the type's permission (D146), or null when no type has such a rule.</summary>
    private IQueryable<int>? OtherDecidable()
    {
        var userId = _currentUser.RequireUserId();
        return _handlers.Values
            .Select(h => h.DecidableWithoutPermission(userId))
            .OfType<IQueryable<int>>()
            .Aggregate((IQueryable<int>?)null, (all, ids) => all is null ? ids : all.Concat(ids));
    }

    /// <summary>The requests the current user decides, in any state: every one of the types they hold, and those of <see cref="OtherDecidable"/>.</summary>
    private IQueryable<ApprovalRequest> Visible()
    {
        var types = AllowedTypes();
        var requests = _context.ApprovalRequests.AsNoTracking();
        return OtherDecidable() is { } others
            ? requests.Where(r => types.Contains(r.Type) || others.Contains(r.Id))
            : requests.Where(r => types.Contains(r.Type));
    }

    private Task<bool> IsVisibleAsync(int id, CancellationToken cancellationToken)
        => Visible().AnyAsync(r => r.Id == id, cancellationToken);

    /// <summary>The requests waiting for the current user: never their own (D40).</summary>
    private IQueryable<ApprovalRequest> Pending()
    {
        var query = Visible().Where(r => r.Status == ApprovalStatus.Pending);

        if (_currentUser.IsSuperAdmin)
            return query;

        var userId = _currentUser.RequireUserId();
        return query.Where(r => r.CreatedBy == null || r.CreatedBy != userId);
    }

    /// <summary>The requests that got an answer (D95); one its requester took back isn't one.</summary>
    private IQueryable<ApprovalRequest> Decided() =>
        Visible().Where(r => r.Status == ApprovalStatus.Approved || r.Status == ApprovalStatus.Rejected);

    /// <summary>Asks each type's handler for its cards, one call per type (D39).</summary>
    private async Task<Dictionary<int, ApprovalCard>> DescribeAsync(IReadOnlyList<RequestRow> rows, CancellationToken cancellationToken)
    {
        var cards = new Dictionary<int, ApprovalCard>();
        foreach (var group in rows.GroupBy(r => r.Type))
        {
            var subjects = group
                .Select(r => new ApprovalSubject(r.Id, r.SubjectId, r.Payload, r.Reason, r.RequestedBy))
                .ToList();
            var described = await _handlers[group.Key].DescribeAsync(subjects, cancellationToken);

            foreach (var subject in subjects)
            {
                if (!described.TryGetValue(subject.Id, out var card))
                    throw new InvalidOperationException($"The {group.Key} handler returned no card for request {subject.Id}.");
                cards[subject.Id] = card;
            }
        }
        return cards;
    }

    private string? MessageOf<T>(Result<T> result)
        => result.MessageKey is { } key ? _localization.Resolve(key, result.MessageArgs ?? []) : result.Message;

    private static ApprovalSubject SubjectOf(ApprovalRequest request)
        => new(request.Id, request.SubjectId, request.Payload, request.Reason, request.CreatedBy);

    private static Result<ApprovalDecisionDto> FailureFrom(Result<bool> failure) => new()
    {
        IsSuccess = false,
        Message = failure.Message,
        MessageKey = failure.MessageKey,
        MessageArgs = failure.MessageArgs,
        StatusCode = failure.StatusCode,
        Errors = failure.Errors
    };

    /// <summary>The saved time marked as UTC, so it goes out with its «Z» and the screen shows Cairo time.</summary>
    private static DateTime AsUtc(DateTime saved) => DateTime.SpecifyKind(saved, DateTimeKind.Utc);

    private static DateTime? AsUtc(DateTime? saved) => saved is { } at ? AsUtc(at) : null;

    private static bool IsUniqueViolation(DbUpdateException exception)
        => exception.InnerException is SqlException { Number: UniqueIndexViolation or UniqueConstraintViolation };

    /// <summary>The columns a list or a card needs.</summary>
    private sealed record RequestRow(
        int Id, ApprovalType Type, int? SubjectId, string? Payload, string Reason,
        string? RequestedBy, string? RequestedByName, DateTime RequestedAt);

    /// <summary>A request in the list, with its decision.</summary>
    private sealed record ListRow(
        RequestRow Request, ApprovalStatus Status, string? DecidedByName, DateTime? DecidedAt, string? DecisionReason);
}
