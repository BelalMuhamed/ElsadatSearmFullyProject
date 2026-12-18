using Application.Common;
using Application.CommonPagination;
using Application.DTOs.Files;
using Application.DTOs.Inventory;
using Application.DTOs.Notifications;
using Application.Services.contract.CurrentUserService;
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

/// <inheritdoc cref="IStockTransferService" />
public sealed class StockTransferService(
    AppDbContext context,
    IStockLedger ledger,
    IDocumentNumberService numbers,
    INotificationPublisher notifications,
    IDocumentPrinter printer,
    ICurrentUserService currentUser,
    ILocalizationService localization) : IStockTransferService
{
    private const string NotFound = "Transfer.NotFound";
    private const string Created = "Transfer.Created";
    private const string InsufficientQuantity = "Stock.InsufficientQuantity";

    /// <inheritdoc />
    public async Task<Result<PagedResult<StockTransferListItemDto>>> ListAsync(StockTransferListQuery query, CancellationToken cancellationToken = default)
    {
        if (query.From is { } first && query.To is { } last && last < first)
            return Result<PagedResult<StockTransferListItemDto>>.FailureKey(ErrorCodes.InvalidDateRange);

        var en = LocalizedNames.IsEnglish(localization.CurrentLanguage);
        var page = await Filtered(query)
            .OrderByDescending(t => t.Id)
            .Select(t => new StockTransferListItemDto(
                t.Id,
                t.Number,
                DateTime.SpecifyKind(t.CreatedAt, DateTimeKind.Utc),
                en ? t.FromWarehouse.NameEn ?? t.FromWarehouse.NameAr : t.FromWarehouse.NameAr,
                en ? t.ToWarehouse.NameEn ?? t.ToWarehouse.NameAr : t.ToWarehouse.NameAr,
                t.Reason.ToString(),
                t.Lines.Count,
                t.Lines.Sum(l => l.Quantity),
                context.Users.Where(u => u.Id == t.CreatedBy).Select(u => u.FullName).FirstOrDefault()))
            .ToPagedResultAsync(query, cancellationToken);
        return Result<PagedResult<StockTransferListItemDto>>.Success(page);
    }

    /// <inheritdoc />
    public async Task<Result<StockTransferDto>> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var en = LocalizedNames.IsEnglish(localization.CurrentLanguage);
        var showCost = currentUser.HasPermission(InventoryPermissions.StockViewCost);
        var transfer = await context.StockTransfers
            .AsNoTracking()
            .Where(t => t.Id == id)
            .Select(t => new StockTransferDto(
                t.Id,
                t.Number,
                DateTime.SpecifyKind(t.CreatedAt, DateTimeKind.Utc),
                t.FromWarehouseId,
                en ? t.FromWarehouse.NameEn ?? t.FromWarehouse.NameAr : t.FromWarehouse.NameAr,
                t.ToWarehouseId,
                en ? t.ToWarehouse.NameEn ?? t.ToWarehouse.NameAr : t.ToWarehouse.NameAr,
                t.Reason.ToString(),
                t.Note,
                t.Lines.Sum(l => l.Quantity),
                context.Users.Where(u => u.Id == t.CreatedBy).Select(u => u.FullName).FirstOrDefault(),
                t.Lines
                    .OrderBy(l => l.Product.NameAr)
                    .Select(l => new StockTransferLineDto(
                        l.ProductId,
                        l.Product.Code,
                        en ? l.Product.NameEn ?? l.Product.NameAr : l.Product.NameAr,
                        l.Quantity,
                        showCost ? l.UnitCost : null))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken);
        return transfer is null
            ? Result<StockTransferDto>.FailureKey(NotFound, HttpStatusCode.NotFound)
            : Result<StockTransferDto>.Success(transfer);
    }

    /// <inheritdoc />
    public async Task<Result<FileDownload>> PrintAsync(int id, CancellationToken cancellationToken = default)
    {
        var found = await GetAsync(id, cancellationToken);
        if (!found.IsSuccess)
            return Result<FileDownload>.FailureFrom(found);

        string Label(string name) => localization.Resolve($"Transfer.Print.{name}");
        var labels = new StockTransferLabels(
            Label("Date"), Label("From"), Label("To"), Label("CreatedBy"), Label("Note"),
            localization.Resolve("Products.Column.code"), localization.Resolve("Products.Column.name"),
            Label("Quantity"), Label("Total"), Label("DeliveredBy"), Label("ReceivedBy"));

        var transfer = found.Data!;
        var file = await printer.PrintAsync(
            new PrintJob(PrintTemplate.StockTransfer, DocumentType.StoreTransfer, transfer.Id, transfer.Number, PaperSize.A4),
            printContext => new StockTransferDocument(printContext, transfer, labels),
            cancellationToken);
        return Result<FileDownload>.Success(file);
    }

    /// <inheritdoc />
    public async Task<Result<CreatedDocumentDto>> CreateAsync(CreateStockTransferRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Lines is not { Count: > 0 })
            return Result<CreatedDocumentDto>.FailureKey("Transfer.NoLines");
        if (QuantityErrors(request.Lines) is { } errors)
            return Result<CreatedDocumentDto>.ValidationFailure(errors);

        var keeperId = await context.Warehouses
            .Where(w => w.Id == request.FromWarehouseId)
            .Select(w => w.KeeperUserId)
            .FirstOrDefaultAsync(cancellationToken);
        if (!TransferApprovalRules.CanTransferAtOnce(
                keeperId, currentUser.RequireUserId(), currentUser.HasPermission(InventoryPermissions.TransfersApprove)))
            return Result<CreatedDocumentDto>.FailureKey("Transfer.NeedsApproval", HttpStatusCode.Forbidden);

        var draft = new StockTransferDraft(
            request.FromWarehouseId!.Value,
            request.ToWarehouseId!.Value,
            TransferReason.Normal,
            string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            [.. request.Lines.Select(l => new StockTransferDraftLine(l.ProductId!.Value, l.Quantity!.Value))]);

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var result = await TransferAsync(draft, cancellationToken);
        if (result.IsSuccess)
            await transaction.CommitAsync(cancellationToken);
        return result;
    }

    /// <inheritdoc />
    public async Task<Result<bool>> CheckAsync(StockTransferDraft draft, CancellationToken cancellationToken = default)
    {
        var check = await CheckedAsync(draft, cancellationToken);
        return check.IsSuccess ? Result<bool>.Success(true) : Result<bool>.FailureFrom(check);
    }

    /// <inheritdoc />
    public async Task<Result<CreatedDocumentDto>> TransferAsync(StockTransferDraft draft, CancellationToken cancellationToken = default)
    {
        if (context.Database.CurrentTransaction is null)
            throw new InvalidOperationException("IStockTransferService.TransferAsync runs inside the caller's transaction (M4 §1.8).");

        var check = await CheckedAsync(draft, cancellationToken);
        if (!check.IsSuccess)
            return Result<CreatedDocumentDto>.FailureFrom(check);
        var (from, to) = check.Data!;

        var transfer = new StockTransfer
        {
            Number = await numbers.NextAsync(DocumentType.StoreTransfer, cancellationToken),
            FromWarehouseId = from.Id,
            ToWarehouseId = to.Id,
            Reason = draft.Reason,
            Note = draft.Note,
            Lines = [.. draft.Lines.Select(l => new StockTransferLine { ProductId = l.ProductId, Quantity = l.Quantity })]
        };
        context.StockTransfers.Add(transfer);
        await context.SaveChangesAsync(cancellationToken);

        // Out first: it returns the source's average cost, and the goods enter the destination at it.
        var moved = await ledger.ApplyAsync(Batch(transfer, [.. draft.Lines.Select(l =>
            new StockMovementLine(l.ProductId, from.Id, StockMovementType.TransferOut, -l.Quantity, CounterpartWarehouseId: to.Id))]), cancellationToken);
        if (!moved.IsSuccess)
            return Result<CreatedDocumentDto>.FailureFrom(moved);

        var costs = moved.Data!.ToDictionary(m => m.ProductId, m => m.UnitCost);
        foreach (var line in transfer.Lines)
            line.UnitCost = costs[line.ProductId];

        // The ledger's save also writes the line costs.
        var received = await ledger.ApplyAsync(Batch(transfer, [.. draft.Lines.Select(l =>
            new StockMovementLine(l.ProductId, to.Id, StockMovementType.TransferIn, l.Quantity, costs[l.ProductId], from.Id))]), cancellationToken);
        if (!received.IsSuccess)
            return Result<CreatedDocumentDto>.FailureFrom(received);

        await NotifyReceiverAsync(transfer, from, to, cancellationToken);

        var result = Result<CreatedDocumentDto>.SuccessKey(Created, new CreatedDocumentDto(transfer.Id, transfer.Number), HttpStatusCode.Created);
        result.MessageArgs = [transfer.Number];
        return result;
    }

    private static StockMovementBatch Batch(StockTransfer transfer, IReadOnlyList<StockMovementLine> lines)
        => new(DocumentType.StoreTransfer, transfer.Id, transfer.Number, lines, AlertLowStock: transfer.Reason != TransferReason.WarehouseClosing);

    /// <summary>The draft's warehouses when it passes every rule.</summary>
    private async Task<Result<WarehousePair>> CheckedAsync(StockTransferDraft draft, CancellationToken cancellationToken)
    {
        if (draft.FromWarehouseId == draft.ToWarehouseId)
            return Result<WarehousePair>.FailureKey("Transfer.SameWarehouse");
        if (draft.Lines.Count == 0)
            return Result<WarehousePair>.FailureKey("Transfer.NoLines");

        var warehouses = await WarehousesAsync(draft, cancellationToken);
        if (!warehouses.IsSuccess)
            return warehouses;
        return await ProductsRefusalAsync(draft, warehouses.Data!.From, cancellationToken) ?? warehouses;
    }

    /// <summary>The source and the destination, both active.</summary>
    private async Task<Result<WarehousePair>> WarehousesAsync(StockTransferDraft draft, CancellationToken cancellationToken)
    {
        var rows = await context.Warehouses
            .AsNoTracking()
            .Where(w => w.Id == draft.FromWarehouseId || w.Id == draft.ToWarehouseId)
            .Select(w => new WarehouseRow(w.Id, w.NameAr, w.NameEn, w.Status, w.KeeperUserId,
                context.StockCounts.Where(c => c.WarehouseId == w.Id && c.Status == StockCountStatus.InProgress).Select(c => c.Number).FirstOrDefault()))
            .ToDictionaryAsync(w => w.Id, cancellationToken);
        if (!rows.TryGetValue(draft.FromWarehouseId, out var from) || !rows.TryGetValue(draft.ToWarehouseId, out var to))
            return Result<WarehousePair>.FailureKey("Warehouse.NotFound", HttpStatusCode.NotFound);

        foreach (var warehouse in new[] { from, to })
        {
            var name = LocalizedNames.Pick(warehouse.NameAr, warehouse.NameEn, localization.CurrentLanguage);
            if (WarehouseRefusals.Of(warehouse.Status, name, warehouse.CountNumber) is { } refusal)
                return Result<WarehousePair>.FailureKey(refusal.Key, HttpStatusCode.Conflict, refusal.Args);
        }

        return Result<WarehousePair>.Success(new WarehousePair(from, to));
    }

    /// <summary>A repeated, unknown or inactive product, or lines above what the source holds (one error per line).</summary>
    private async Task<Result<WarehousePair>?> ProductsRefusalAsync(StockTransferDraft draft, WarehouseRow from, CancellationToken cancellationToken)
    {
        var ids = draft.Lines.Select(l => l.ProductId).Distinct().ToList();
        var products = await context.Products
            .AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .Select(p => new
            {
                p.Id,
                p.NameAr,
                p.NameEn,
                p.IsActive,
                Available = context.Stocks.Where(s => s.ProductId == p.Id && s.WarehouseId == from.Id).Sum(s => (decimal?)s.Quantity) ?? 0
            })
            .ToDictionaryAsync(p => p.Id, cancellationToken);
        if (products.Count != ids.Count)
            return Result<WarehousePair>.FailureKey("Product.NotFound", HttpStatusCode.NotFound);

        var language = localization.CurrentLanguage;
        string Name(int id) => LocalizedNames.Pick(products[id].NameAr, products[id].NameEn, language);

        if (draft.Lines.GroupBy(l => l.ProductId).FirstOrDefault(g => g.Count() > 1) is { } repeated)
            return Result<WarehousePair>.FailureKey("Transfer.DuplicateProduct", HttpStatusCode.BadRequest, Name(repeated.Key));
        // Closing a warehouse empties it, inactive products included.
        if (draft.Reason == TransferReason.Normal && products.Values.FirstOrDefault(p => !p.IsActive) is { } inactive)
            return Result<WarehousePair>.FailureKey("Product.Inactive", HttpStatusCode.Conflict, Name(inactive.Id));

        var warehouseName = LocalizedNames.Pick(from.NameAr, from.NameEn, language);
        object[] Shortage(int id) => [Name(id), warehouseName, Quantities.Format(products[id].Available)];
        bool IsShort(StockTransferDraftLine line) => line.Quantity > products[line.ProductId].Available;

        var errors = LineErrors(draft.Lines, l => IsShort(l) ? localization.Resolve(InsufficientQuantity, Shortage(l.ProductId)) : null);
        if (errors is null)
            return null;

        var failure = Result<WarehousePair>.FailureKey(
            InsufficientQuantity, HttpStatusCode.Conflict, Shortage(draft.Lines.First(IsShort).ProductId));
        failure.Errors = errors;
        return failure;
    }

    /// <summary>The lines whose quantity isn't one, or null.</summary>
    internal static Dictionary<string, string[]>? QuantityErrors(IReadOnlyList<CreateStockTransferLineRequest> lines)
        => LineErrors(lines, l => Quantities.IsValidLine(l.Quantity) ? null : "Common.InvalidValue");

    /// <summary><c>lines[i].quantity</c> errors, or null when every line passes.</summary>
    private static Dictionary<string, string[]>? LineErrors<T>(IReadOnlyList<T> lines, Func<T, string?> errorOf)
    {
        var errors = new Dictionary<string, string[]>();
        for (var i = 0; i < lines.Count; i++)
        {
            if (errorOf(lines[i]) is { } error)
                errors[$"lines[{i}].quantity"] = [error];
        }

        return errors.Count == 0 ? null : errors;
    }

    /// <summary>«تحويل TR-0094 من السادات: 3 صنف · 60 قطعة» to the receiving warehouse's keeper, if it has one.</summary>
    private async Task NotifyReceiverAsync(StockTransfer transfer, WarehouseRow from, WarehouseRow to, CancellationToken cancellationToken)
    {
        if (to.KeeperUserId is not { } keeperId)
            return;

        await notifications.PublishAsync(new NotificationMessage(
            NotificationType.StockTransferReceived,
            "Notification.StockTransferReceived",
            [
                NotificationArg.Of(transfer.Number),
                NotificationArg.Of(from.NameAr),
                NotificationArg.Of(transfer.Lines.Count.ToString(CultureInfo.InvariantCulture)),
                NotificationArg.Of(Quantities.Format(transfer.Lines.Sum(l => l.Quantity)))
            ],
            NotificationLinks.StockTransfer,
            transfer.Id.ToString(CultureInfo.InvariantCulture)), [keeperId], cancellationToken);
    }

    private IQueryable<StockTransfer> Filtered(StockTransferListQuery query)
    {
        var transfers = context.StockTransfers.AsNoTracking();
        if (query.WarehouseId is { } warehouseId)
            transfers = transfers.Where(t => t.FromWarehouseId == warehouseId || t.ToWarehouseId == warehouseId);
        if (query.From is { } from)
        {
            var start = CompanyClock.StartOfDayUtc(from);
            transfers = transfers.Where(t => t.CreatedAt >= start);
        }
        if (query.To is { } to)
        {
            var end = CompanyClock.StartOfDayUtc(to.AddDays(1));
            transfers = transfers.Where(t => t.CreatedAt < end);
        }
        if (query.Search?.Trim() is { Length: > 0 } term)
        {
            var codeStart = ProductCodes.Normalize(term);
            transfers = transfers.Where(t => t.Number.Contains(term) || t.Lines.Any(l =>
                l.Product.NameAr.Contains(term) || (l.Product.NameEn != null && l.Product.NameEn.Contains(term)) || l.Product.Code.StartsWith(codeStart)));
        }
        return transfers;
    }

    private sealed record WarehouseRow(int Id, string NameAr, string? NameEn, WarehouseStatus Status, string? KeeperUserId, string? CountNumber);

    private sealed record WarehousePair(WarehouseRow From, WarehouseRow To);
}
