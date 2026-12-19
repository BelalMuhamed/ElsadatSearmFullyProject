using Application.Common;
using Application.CommonPagination;
using Application.DTOs.FinanceDtos.Posting;
using Application.DTOs.Inventory;
using Application.DTOs.Notifications;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Finance;
using Application.Services.contract.Inventory;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Notifications;
using Application.Services.contract.Numbering;
using Domain.Common;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Printing;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Net;

namespace Infrastructure.Services.Inventory;

/// <inheritdoc cref="IStockCountService" />
/// <remarks>
/// Locks (D135), always in this order: the warehouse row (start, cancel, approve), then the count row (every
/// change), so two people saving, or one saving while another approves, run one after the other.
/// </remarks>
public sealed class StockCountService(
    AppDbContext context,
    IDocumentNumberService numbers,
    IStockLedger ledger,
    IJournalPostingService journal,
    INotificationPublisher notifications,
    ICurrentUserService currentUser,
    ILocalizationService localization,
    TimeProvider timeProvider) : IStockCountService
{
    private const string NotFound = "StockCount.NotFound";
    private const string NotInProgress = "StockCount.NotInProgress";
    private const string NotFullyCounted = "StockCount.NotFullyCounted";
    private const string Saved = "StockCount.Saved";
    private const string NotAllowed = "StockCount.NotAllowed";

    /// <summary>The entry's statement; data, written in the company's language like other system entries.</summary>
    private const string EntryDescriptionFormat = "فروقات جرد {0} · {1}";

    /// <inheritdoc />
    public async Task<Result<PagedResult<StockCountListItemDto>>> ListAsync(StockCountListQuery query, CancellationToken cancellationToken = default)
    {
        if (query.From is { } first && query.To is { } last && last < first)
            return Result<PagedResult<StockCountListItemDto>>.FailureKey(ErrorCodes.InvalidDateRange);

        var counts = context.StockCounts.AsNoTracking();
        if (query.WarehouseId is { } warehouseId)
            counts = counts.Where(c => c.WarehouseId == warehouseId);
        if (query.Status is { } status)
            counts = counts.Where(c => c.Status == status);
        if (query.From is { } from)
        {
            var start = CompanyClock.StartOfDayUtc(from);
            counts = counts.Where(c => c.StartedAt >= start);
        }
        if (query.To is { } to)
        {
            var end = CompanyClock.StartOfDayUtc(to.AddDays(1));
            counts = counts.Where(c => c.StartedAt < end);
        }

        var en = LocalizedNames.IsEnglish(localization.CurrentLanguage);
        var showCost = currentUser.HasPermission(InventoryPermissions.StockViewCost);
        var page = await counts
            .OrderByDescending(c => c.Id)
            .Select(c => new StockCountListItemDto(
                c.Id,
                c.Number,
                en ? c.Warehouse.NameEn ?? c.Warehouse.NameAr : c.Warehouse.NameAr,
                c.Status.ToString(),
                DateTime.SpecifyKind(c.StartedAt, DateTimeKind.Utc),
                context.Users.Where(u => u.Id == c.StartedBy).Select(u => u.FullName).FirstOrDefault(),
                c.ApprovedAt == null ? null : DateTime.SpecifyKind(c.ApprovedAt.Value, DateTimeKind.Utc),
                c.Lines.Count,
                c.Lines.Count(l => l.CountedQuantity != null && l.CountedQuantity != l.BookQuantity),
                // SQL's ROUND, the same as StockCountRules.DifferenceValue.
                showCost
                    ? c.Lines.Where(l => l.CountedQuantity != null)
                        .Sum(l => (decimal?)Math.Round((l.CountedQuantity!.Value - l.BookQuantity) * l.UnitCost, 2)) ?? 0
                    : null))
            .ToPagedResultAsync(query, cancellationToken);
        return Result<PagedResult<StockCountListItemDto>>.Success(page);
    }

    /// <inheritdoc />
    public async Task<Result<StockCountDto>> GetAsync(int id, bool differencesOnly, CancellationToken cancellationToken = default)
    {
        var language = localization.CurrentLanguage;
        var en = LocalizedNames.IsEnglish(language);
        var count = await context.StockCounts
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new
            {
                c.Id,
                c.Number,
                c.WarehouseId,
                WarehouseName = en ? c.Warehouse.NameEn ?? c.Warehouse.NameAr : c.Warehouse.NameAr,
                c.Status,
                c.StartedAt,
                StartedBy = context.Users.Where(u => u.Id == c.StartedBy).Select(u => u.FullName).FirstOrDefault(),
                c.ApprovedAt,
                ApprovedBy = context.Users.Where(u => u.Id == c.ApprovedBy).Select(u => u.FullName).FirstOrDefault(),
                c.CancelledAt,
                CancelledBy = context.Users.Where(u => u.Id == c.CancelledBy).Select(u => u.FullName).FirstOrDefault(),
                c.CancelReason,
                c.JournalEntryId,
                JournalEntryNumber = c.JournalEntry == null ? null : c.JournalEntry.EntryNumber
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (count is null)
            return Result<StockCountDto>.FailureKey(NotFound, HttpStatusCode.NotFound);

        var rows = await context.StockCountLines
            .AsNoTracking()
            .Where(l => l.StockCountId == id)
            .OrderBy(l => en ? l.Product.NameEn ?? l.Product.NameAr : l.Product.NameAr)
            .Select(l => new
            {
                l.ProductId,
                l.Product.Code,
                Name = en ? l.Product.NameEn ?? l.Product.NameAr : l.Product.NameAr,
                l.BookQuantity,
                l.CountedQuantity,
                l.UnitCost,
                l.Note
            })
            .ToListAsync(cancellationToken);

        var showCost = currentUser.HasPermission(InventoryPermissions.StockViewCost);
        var lines = rows.Select(l =>
        {
            var figures = new StockCountFigures(l.BookQuantity, l.CountedQuantity, l.UnitCost);
            return new StockCountLineDto(
                l.ProductId, l.Code, l.Name, l.BookQuantity, l.CountedQuantity,
                StockCountRules.Difference(figures),
                showCost ? l.UnitCost : null,
                showCost ? StockCountRules.DifferenceValue(figures) : null,
                l.Note);
        }).ToList();

        var totals = StockCountRules.Totals(rows.Select(l => new StockCountFigures(l.BookQuantity, l.CountedQuantity, l.UnitCost)));
        var counted = rows.Count(l => l.CountedQuantity is not null);
        var blocked = ApproveRefusal(count.Status, rows.Count - counted);
        var canCount = count.Status == StockCountStatus.InProgress
            && currentUser.HasPermission(InventoryPermissions.StockCountsCreate)
            && await context.WarehouseKeepers.MayCountAsync(count.WarehouseId, currentUser, cancellationToken);
        static bool Differs(StockCountLineDto line) => line.Difference is not (null or 0);

        return Result<StockCountDto>.Success(new StockCountDto(
            count.Id,
            count.Number,
            count.WarehouseId,
            count.WarehouseName,
            count.Status.ToString(),
            DateTime.SpecifyKind(count.StartedAt, DateTimeKind.Utc),
            count.StartedBy,
            Utc(count.ApprovedAt),
            count.ApprovedBy,
            Utc(count.CancelledAt),
            count.CancelledBy,
            count.CancelReason,
            count.JournalEntryId,
            count.JournalEntryNumber,
            counted,
            rows.Count,
            new StockCountSummaryDto(
                totals.Matching,
                totals.ShortItems, totals.ShortQuantity, showCost ? totals.ShortValue : null,
                totals.OverItems, totals.OverQuantity, showCost ? totals.OverValue : null,
                showCost ? totals.NetValue : null),
            [.. lines.Where(l => Differs(l) && string.IsNullOrWhiteSpace(l.Note)).Select(l => l.Name)],
            canCount,
            blocked is null,
            blocked is null ? null : localization.Resolve(blocked.Key, blocked.Args),
            differencesOnly ? [.. lines.Where(Differs)] : lines));
    }

    /// <inheritdoc />
    public async Task<Result<CreatedDocumentDto>> StartAsync(StartStockCountRequest request, CancellationToken cancellationToken = default)
    {
        var warehouseId = request.WarehouseId!.Value;
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        // Waits for the running movements, so the book quantities below are final (D135).
        await WarehouseLocks.ExclusiveAsync(context, [warehouseId], cancellationToken);

        var warehouse = await context.Warehouses.FirstOrDefaultAsync(w => w.Id == warehouseId, cancellationToken);
        if (warehouse is null)
            return Result<CreatedDocumentDto>.FailureKey("Warehouse.NotFound", HttpStatusCode.NotFound);
        var name = LocalizedNames.Pick(warehouse.NameAr, warehouse.NameEn, localization.CurrentLanguage);
        if (!await context.WarehouseKeepers.MayCountAsync(warehouseId, currentUser, cancellationToken))
            return Result<CreatedDocumentDto>.FailureKey(NotAllowed, HttpStatusCode.Forbidden, name);
        var running = await context.StockCounts.RunningNumberAsync(warehouseId, cancellationToken);
        if (WarehouseRefusals.Of(warehouse.Status, name, running) is { } refusal)
            return Result<CreatedDocumentDto>.FailureKey(refusal.Key, HttpStatusCode.Conflict, refusal.Args);

        var book = await context.Stocks
            .AsNoTracking()
            .Where(s => s.WarehouseId == warehouseId)
            .Select(s => new { s.ProductId, s.Quantity, s.AvgCost })
            .ToListAsync(cancellationToken);
        var count = new StockCount
        {
            Number = await numbers.NextAsync(DocumentType.StockCount, cancellationToken),
            WarehouseId = warehouseId,
            StartedAt = UtcNow(),
            StartedBy = currentUser.UserId,
            Lines = [.. book.Select(s => new StockCountLine { ProductId = s.ProductId, BookQuantity = s.Quantity, UnitCost = s.AvgCost })]
        };
        context.StockCounts.Add(count);
        warehouse.Status = WarehouseStatus.Counting;
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Document("StockCount.Started", count, HttpStatusCode.Created);
    }

    /// <inheritdoc />
    public async Task<Result<StockCountDto>> SaveLinesAsync(int id, SaveStockCountLinesRequest request, CancellationToken cancellationToken = default)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var open = await OpenAsync(id, cancellationToken);
        if (!open.IsSuccess)
            return Result<StockCountDto>.FailureFrom(open);

        var lines = await context.StockCountLines.Where(l => l.StockCountId == id).ToDictionaryAsync(l => l.ProductId, cancellationToken);
        var errors = new Dictionary<string, string[]>();
        var seen = new HashSet<int>();
        for (var i = 0; i < request.Lines.Count; i++)
        {
            var sent = request.Lines[i];
            if (!seen.Add(sent.ProductId!.Value) || !lines.TryGetValue(sent.ProductId.Value, out var line))
            {
                errors[$"lines[{i}].productId"] = ["Common.InvalidValue"];
                continue;
            }
            if (sent.CountedQuantity is { } quantity && !Quantities.IsValidCount(quantity))
            {
                errors[$"lines[{i}].countedQuantity"] = ["Common.InvalidValue"];
                continue;
            }

            line.CountedQuantity = sent.CountedQuantity;
            line.Note = string.IsNullOrWhiteSpace(sent.Note) ? null : sent.Note.Trim();
        }
        if (errors.Count > 0)
            return Result<StockCountDto>.ValidationFailure(errors);

        await context.SaveChangesAsync(cancellationToken);
        await NotifyWhenReadyAsync(open.Data!, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await ReadBackAsync(id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<StockCountDto>> AddLineAsync(int id, AddStockCountLineRequest request, CancellationToken cancellationToken = default)
    {
        var productId = request.ProductId!.Value;
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var open = await OpenAsync(id, cancellationToken);
        if (!open.IsSuccess)
            return Result<StockCountDto>.FailureFrom(open);

        var product = await context.Products
            .AsNoTracking()
            .Where(p => p.Id == productId)
            .Select(p => new { p.NameAr, p.NameEn, p.IsActive })
            .FirstOrDefaultAsync(cancellationToken);
        if (product is null)
            return Result<StockCountDto>.FailureKey("Product.NotFound", HttpStatusCode.NotFound);
        if (await context.StockCountLines.AnyAsync(l => l.StockCountId == id && l.ProductId == productId, cancellationToken))
            return Result<StockCountDto>.FailureKey("StockCount.LineExists", HttpStatusCode.Conflict);
        if (!product.IsActive)
            return Result<StockCountDto>.FailureKey("Product.Inactive", HttpStatusCode.Conflict,
                LocalizedNames.Pick(product.NameAr, product.NameEn, localization.CurrentLanguage));

        var costs = await LastPurchaseCostsAsync([productId], cancellationToken);
        context.StockCountLines.Add(new StockCountLine { StockCountId = id, ProductId = productId, UnitCost = costs.GetValueOrDefault(productId) });
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await ReadBackAsync(id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<int>> ApplyImportAsync(int id, IReadOnlyList<StockCountImportRow> rows, CancellationToken cancellationToken = default)
    {
        var open = await OpenAsync(id, cancellationToken);
        if (!open.IsSuccess)
            return Result<int>.FailureFrom(open);

        var codes = rows.Select(r => r.Code).ToList();
        var productIds = await context.Products.Where(p => codes.Contains(p.Code)).ToDictionaryAsync(p => p.Code, p => p.Id, cancellationToken);
        var lines = await context.StockCountLines.Where(l => l.StockCountId == id).ToDictionaryAsync(l => l.ProductId, cancellationToken);
        var costs = await LastPurchaseCostsAsync([.. productIds.Values.Where(p => !lines.ContainsKey(p))], cancellationToken);
        foreach (var row in rows)
        {
            var productId = productIds[row.Code];
            if (!lines.TryGetValue(productId, out var line))
            {
                line = new StockCountLine { StockCountId = id, ProductId = productId, UnitCost = costs.GetValueOrDefault(productId) };
                context.StockCountLines.Add(line);
            }

            line.CountedQuantity = row.CountedQuantity;
            line.Note = row.Note ?? line.Note;
        }

        await context.SaveChangesAsync(cancellationToken);
        await NotifyWhenReadyAsync(open.Data!, cancellationToken);
        return Result<int>.Success(rows.Count);
    }

    /// <inheritdoc />
    public async Task<Result<ApprovedStockCountDto>> ApproveAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var open = await OpenToCloseAsync(id, cancellationToken);
        if (!open.IsSuccess)
            return Result<ApprovedStockCountDto>.FailureFrom(open);

        var count = open.Data!;
        var lines = await context.StockCountLines.AsNoTracking().Where(l => l.StockCountId == id).OrderBy(l => l.ProductId).ToListAsync(cancellationToken);
        if (ApproveRefusal(count.Status, lines.Count(l => l.CountedQuantity is null)) is { } refusal)
            return Result<ApprovedStockCountDto>.FailureKey(refusal.Key, HttpStatusCode.Conflict, refusal.Args);

        var moves = lines
            .Select(l => new StockMovementLine(l.ProductId, count.WarehouseId, StockMovementType.CountDifference,
                l.CountedQuantity!.Value - l.BookQuantity, l.UnitCost))
            .Where(m => m.Quantity != 0)
            .ToList();
        if (moves.Count > 0)
        {
            // The warehouse was frozen since the start, so the book can't have moved: a refusal is a defect and rolls back (D24).
            var moved = await ledger.ApplyAsync(new StockMovementBatch(DocumentType.StockCount, count.Id, count.Number, moves), cancellationToken);
            if (!moved.IsSuccess)
                throw new InvalidOperationException($"The count's differences were refused: {moved.MessageKey}.");
        }

        var net = StockCountRules.Totals(lines.Select(l => new StockCountFigures(l.BookQuantity, l.CountedQuantity, l.UnitCost))).NetValue;
        var entryNumber = net == 0 ? null : await PostDifferencesAsync(count, net, cancellationToken);

        count.Status = StockCountStatus.Approved;
        count.ApprovedAt = UtcNow();
        count.ApprovedBy = currentUser.UserId;
        count.Warehouse.Status = WarehouseStatus.Active;
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var result = Result<ApprovedStockCountDto>.SuccessKey("StockCount.Approved", new ApprovedStockCountDto(entryNumber));
        result.MessageArgs = [count.Number];
        return result;
    }

    /// <inheritdoc />
    public async Task<Result<CreatedDocumentDto>> CancelAsync(int id, CancelStockCountRequest request, CancellationToken cancellationToken = default)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var open = await OpenToCloseAsync(id, cancellationToken);
        if (!open.IsSuccess)
            return Result<CreatedDocumentDto>.FailureFrom(open);

        var count = open.Data!;
        count.Status = StockCountStatus.Cancelled;
        count.CancelledAt = UtcNow();
        count.CancelledBy = currentUser.UserId;
        count.CancelReason = request.Reason.Trim();
        count.Warehouse.Status = WarehouseStatus.Active;
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Document("StockCount.Cancelled", count, HttpStatusCode.OK);
    }

    /// <summary>One entry for the net: a loss debits «فروقات الجرد» and credits inventory, a gain the other way round.</summary>
    private async Task<string> PostDifferencesAsync(StockCount count, decimal net, CancellationToken cancellationToken)
    {
        var amount = Math.Abs(net);
        var (debit, credit) = net < 0
            ? (SystemAccountCode.StockCountDifferences, SystemAccountCode.Inventory)
            : (SystemAccountCode.Inventory, SystemAccountCode.StockCountDifferences);
        var draft = new JournalDraft(
            CompanyClock.Now(timeProvider).Date,
            string.Format(CultureInfo.InvariantCulture, EntryDescriptionFormat, count.Number, count.Warehouse.NameAr),
            JournalSourceType.StockCount,
            count.Id,
            [JournalDraftLine.DebitTo(debit, amount), JournalDraftLine.CreditTo(credit, amount)]);
        var posted = await journal.PostAsync(draft, cancellationToken);
        if (!posted.IsSuccess)
            throw new InvalidOperationException($"The count's entry was refused: {posted.MessageKey}.");

        count.JournalEntryId = posted.Data!.Id;
        return posted.Data.EntryNumber;
    }

    /// <summary>The running count of a warehouse the user may count (D151), locked until the transaction ends: for changing its lines.</summary>
    private async Task<Result<StockCount>> OpenAsync(int id, CancellationToken cancellationToken)
    {
        await context.Database
            .SqlQuery<int>($"SELECT [Id] AS [Value] FROM [dbo].[StockCounts] WITH (UPDLOCK, HOLDLOCK, ROWLOCK) WHERE [Id] = {id}")
            .ToListAsync(cancellationToken);
        var count = await context.StockCounts.Include(c => c.Warehouse).FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (count is null)
            return Result<StockCount>.FailureKey(NotFound, HttpStatusCode.NotFound);
        if (!await context.WarehouseKeepers.MayCountAsync(count.WarehouseId, currentUser, cancellationToken))
            return Result<StockCount>.FailureKey(NotAllowed, HttpStatusCode.Forbidden,
                LocalizedNames.Pick(count.Warehouse.NameAr, count.Warehouse.NameEn, localization.CurrentLanguage));
        return count.Status == StockCountStatus.InProgress
            ? Result<StockCount>.Success(count)
            : Result<StockCount>.FailureKey(NotInProgress, HttpStatusCode.Conflict, StatusName(count.Status));
    }

    /// <summary>The running count with its warehouse's row locked first: for approving or cancelling it.</summary>
    private async Task<Result<StockCount>> OpenToCloseAsync(int id, CancellationToken cancellationToken)
    {
        // A count never changes its warehouse, so reading it before the lock is safe.
        var warehouseId = await context.StockCounts.Where(c => c.Id == id).Select(c => (int?)c.WarehouseId).FirstOrDefaultAsync(cancellationToken);
        if (warehouseId is null)
            return Result<StockCount>.FailureKey(NotFound, HttpStatusCode.NotFound);

        await WarehouseLocks.ExclusiveAsync(context, [warehouseId.Value], cancellationToken);
        return await OpenAsync(id, cancellationToken);
    }

    /// <summary>The unit cost of each product's last purchase in any warehouse (M4 §1.9); a product never bought is absent.</summary>
    private async Task<Dictionary<int, decimal>> LastPurchaseCostsAsync(IReadOnlyCollection<int> productIds, CancellationToken cancellationToken)
    {
        var lastIds = context.StockMovements
            .Where(m => productIds.Contains(m.ProductId) && m.Type == StockMovementType.Purchase)
            .GroupBy(m => m.ProductId)
            .Select(g => g.Max(m => m.Id));
        return await context.StockMovements
            .AsNoTracking()
            .Where(m => lastIds.Contains(m.Id))
            .ToDictionaryAsync(m => m.ProductId, m => m.UnitCost, cancellationToken);
    }

    /// <summary>Tells the approvers, once per count, that every line is counted (D136). Runs in the caller's transaction.</summary>
    private async Task NotifyWhenReadyAsync(StockCount count, CancellationToken cancellationToken)
    {
        if (count.ReadyNotifiedAt is not null
            || !await context.StockCountLines.AnyAsync(l => l.StockCountId == count.Id, cancellationToken)
            || await context.StockCountLines.AnyAsync(l => l.StockCountId == count.Id && l.CountedQuantity == null, cancellationToken))
            return;

        count.ReadyNotifiedAt = UtcNow();
        await context.SaveChangesAsync(cancellationToken);
        await notifications.PublishToPermissionAsync(
            new NotificationMessage(
                NotificationType.StockCountReady,
                "Notification.StockCountReady",
                [NotificationArg.Of(count.Number), NotificationArg.Of(count.Warehouse.NameAr)],
                NotificationLinks.StockCount,
                count.Id.ToString(CultureInfo.InvariantCulture)),
            InventoryPermissions.StockCountsApprove,
            currentUser.UserId is { } userId ? [userId] : null,
            cancellationToken);
    }

    /// <summary>Why the count can't be approved; null when it can.</summary>
    private Refusal? ApproveRefusal(StockCountStatus status, int uncounted)
    {
        if (status != StockCountStatus.InProgress)
            return new Refusal(NotInProgress, [StatusName(status)]);
        return uncounted > 0 ? new Refusal(NotFullyCounted, [uncounted]) : null;
    }

    private async Task<Result<StockCountDto>> ReadBackAsync(int id, CancellationToken cancellationToken)
    {
        var result = await GetAsync(id, differencesOnly: false, cancellationToken);
        result.MessageKey = Saved;
        return result;
    }

    private static Result<CreatedDocumentDto> Document(string messageKey, StockCount count, HttpStatusCode status)
    {
        var result = Result<CreatedDocumentDto>.SuccessKey(messageKey, new CreatedDocumentDto(count.Id, count.Number), status);
        result.MessageArgs = [count.Number];
        return result;
    }

    private string StatusName(StockCountStatus status) => localization.Resolve($"StockCount.Status.{status}");

    private DateTime UtcNow() => timeProvider.GetUtcNow().UtcDateTime;

    private static DateTime? Utc(DateTime? value) => value is { } time ? DateTime.SpecifyKind(time, DateTimeKind.Utc) : null;
}
