using Application.Common;
using Application.CommonPagination;
using Application.DTOs.Approvals;
using Application.DTOs.Inventory;
using Application.Services.contract.Approvals;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Inventory;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Domain.Entities;
using Domain.Entities.Approvals;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Infrastructure.Services.Inventory;

/// <inheritdoc cref="IStockTransferRequestService" />
public sealed class StockTransferRequestService(
    AppDbContext context,
    IStockTransferService transfers,
    IApprovalService approvals,
    ICurrentUserService currentUser,
    ILocalizationService localization) : IStockTransferRequestService
{
    internal const string NotFound = "Transfer.RequestNotFound";

    private IQueryable<ApprovalRequest> Approvals => context.ApprovalRequests.AsNoTracking().Where(a => a.Type == ApprovalType.StockTransfer);

    /// <inheritdoc />
    public async Task<Result<PagedResult<StockTransferRequestListItemDto>>> ListMineAsync(PageRequest query, CancellationToken cancellationToken = default)
    {
        var userId = currentUser.RequireUserId();
        var en = LocalizedNames.IsEnglish(localization.CurrentLanguage);
        var page = await context.StockTransferRequests
            .AsNoTracking()
            .Where(r => r.CreatedBy == userId)
            .Join(Approvals, r => (int?)r.Id, a => a.SubjectId, (r, a) => new { r, a })
            .OrderByDescending(x => x.r.Id)
            .Select(x => new StockTransferRequestListItemDto(
                x.r.Id,
                x.a.Id,
                DateTime.SpecifyKind(x.r.CreatedAt, DateTimeKind.Utc),
                en ? x.r.FromWarehouse.NameEn ?? x.r.FromWarehouse.NameAr : x.r.FromWarehouse.NameAr,
                en ? x.r.ToWarehouse.NameEn ?? x.r.ToWarehouse.NameAr : x.r.ToWarehouse.NameAr,
                x.r.Lines.Count,
                x.r.Lines.Sum(l => l.Quantity),
                x.a.Status == ApprovalStatus.Approved ? x.r.Lines.Sum(l => l.ApprovedQuantity) : null,
                x.a.Status,
                context.Users.Where(u => u.Id == x.a.DecidedBy).Select(u => u.FullName).FirstOrDefault(),
                x.a.DecidedAt == null ? null : DateTime.SpecifyKind(x.a.DecidedAt.Value, DateTimeKind.Utc),
                x.a.DecisionReason,
                x.r.StockTransferId,
                x.r.StockTransfer == null ? null : x.r.StockTransfer.Number))
            .ToPagedResultAsync(query, cancellationToken);
        return Result<PagedResult<StockTransferRequestListItemDto>>.Success(page);
    }

    /// <inheritdoc />
    public async Task<Result<StockTransferRequestDto>> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var userId = currentUser.RequireUserId();
        var language = localization.CurrentLanguage;
        var en = LocalizedNames.IsEnglish(language);
        var row = await context.StockTransferRequests
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Join(Approvals, r => (int?)r.Id, a => a.SubjectId, (r, a) => new
            {
                ApprovalId = a.Id,
                r.CreatedAt,
                r.CreatedBy,
                RequestedByName = context.Users.Where(u => u.Id == r.CreatedBy).Select(u => u.FullName).FirstOrDefault(),
                r.FromWarehouse.KeeperUserId,
                From = new WarehouseState(r.FromWarehouse.NameAr, r.FromWarehouse.NameEn, r.FromWarehouse.Status,
                    context.StockCounts.Where(c => c.WarehouseId == r.FromWarehouseId && c.Status == StockCountStatus.InProgress).Select(c => c.Number).FirstOrDefault()),
                To = new WarehouseState(r.ToWarehouse.NameAr, r.ToWarehouse.NameEn, r.ToWarehouse.Status,
                    context.StockCounts.Where(c => c.WarehouseId == r.ToWarehouseId && c.Status == StockCountStatus.InProgress).Select(c => c.Number).FirstOrDefault()),
                a.Reason,
                a.Status,
                DecidedByName = context.Users.Where(u => u.Id == a.DecidedBy).Select(u => u.FullName).FirstOrDefault(),
                a.DecidedAt,
                a.DecisionReason,
                r.StockTransferId,
                TransferNumber = r.StockTransfer == null ? null : r.StockTransfer.Number,
                Lines = r.Lines
                    .OrderBy(l => l.Product.NameAr)
                    .Select(l => new StockTransferRequestLineDto(
                        l.ProductId,
                        l.Product.Code,
                        en ? l.Product.NameEn ?? l.Product.NameAr : l.Product.NameAr,
                        l.Quantity,
                        context.Stocks.Where(s => s.ProductId == l.ProductId && s.WarehouseId == r.FromWarehouseId).Sum(s => (decimal?)s.Quantity) ?? 0,
                        l.ApprovedQuantity))
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        var decides = row is not null && CanTransferAtOnce(row.KeeperUserId, userId);
        if (row is null || (!decides && row.CreatedBy != userId))
            return Result<StockTransferRequestDto>.FailureKey(NotFound, HttpStatusCode.NotFound);

        var pending = row.Status == ApprovalStatus.Pending;
        var refusal = pending ? row.From.Refusal(language) ?? row.To.Refusal(language) : null;
        return Result<StockTransferRequestDto>.Success(new StockTransferRequestDto(
            id,
            row.ApprovalId,
            DateTime.SpecifyKind(row.CreatedAt, DateTimeKind.Utc),
            row.RequestedByName,
            row.From.Name(language),
            row.To.Name(language),
            row.Reason,
            row.Status,
            row.DecidedByName,
            row.DecidedAt is { } decidedAt ? DateTime.SpecifyKind(decidedAt, DateTimeKind.Utc) : null,
            row.DecisionReason,
            row.StockTransferId,
            row.TransferNumber,
            pending && decides && ApprovalRules.CanDecide(row.CreatedBy, userId, currentUser.IsSuperAdmin),
            refusal is null ? null : localization.Resolve(refusal.Key, refusal.Args),
            row.Lines));
    }

    /// <inheritdoc />
    public async Task<Result<int>> CreateAsync(CreateStockTransferRequestRequest request, CancellationToken cancellationToken = default)
    {
        if (ApprovalRules.NormalizeReason(request.Reason) is not { } reason)
            return Result<int>.FailureKey(ApprovalErrorCodes.ReasonRequired);
        if (StockTransferService.QuantityErrors(request.Lines) is { } errors)
            return Result<int>.ValidationFailure(errors);

        var draft = new StockTransferDraft(
            request.FromWarehouseId!.Value,
            request.ToWarehouseId!.Value,
            TransferReason.Normal,
            reason,
            [.. request.Lines.Select(l => new StockTransferDraftLine(l.ProductId!.Value, l.Quantity!.Value))]);
        var check = await transfers.CheckAsync(draft, cancellationToken);
        if (!check.IsSuccess)
            return Result<int>.FailureFrom(check);

        var keeperId = await context.Warehouses
            .Where(w => w.Id == draft.FromWarehouseId)
            .Select(w => w.KeeperUserId)
            .FirstOrDefaultAsync(cancellationToken);
        if (CanTransferAtOnce(keeperId, currentUser.RequireUserId()))
            return Result<int>.FailureKey("Transfer.NoApprovalNeeded", HttpStatusCode.Conflict);

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var asked = new StockTransferRequest
        {
            FromWarehouseId = draft.FromWarehouseId,
            ToWarehouseId = draft.ToWarehouseId,
            Lines = [.. draft.Lines.Select(l => new StockTransferRequestLine { ProductId = l.ProductId, Quantity = l.Quantity })]
        };
        context.StockTransferRequests.Add(asked);
        await context.SaveChangesAsync(cancellationToken);

        var submitted = await approvals.SubmitAsync(new ApprovalSubmission(ApprovalType.StockTransfer, asked.Id, reason), cancellationToken);
        if (!submitted.IsSuccess)
            return Result<int>.FailureFrom(submitted);

        await transaction.CommitAsync(cancellationToken);
        return Result<int>.SuccessKey("Transfer.Requested", asked.Id, HttpStatusCode.Created);
    }

    /// <inheritdoc />
    public async Task<Result<CreatedDocumentDto>> ApproveAsync(int id, ApproveStockTransferRequestRequest request, CancellationToken cancellationToken = default)
    {
        var found = await GetAsync(id, cancellationToken);
        if (!found.IsSuccess)
            return Result<CreatedDocumentDto>.FailureFrom(found);

        var asked = found.Data!.Lines.Select(l => l.ProductId).ToHashSet();
        var products = request.Lines.Select(l => l.ProductId ?? 0).ToHashSet();
        if (request.Lines.Count != asked.Count || !products.SetEquals(asked))
            return Result<CreatedDocumentDto>.FailureKey("Transfer.RequestLinesMismatch");

        var errors = new Dictionary<string, string[]>();
        for (var i = 0; i < request.Lines.Count; i++)
        {
            // More than was asked is fine (D149); what the source holds is checked when the goods move.
            if (request.Lines[i].Quantity is not { } quantity || !Quantities.IsValidCount(quantity))
                errors[$"lines[{i}].quantity"] = ["Transfer.ApprovedQuantityInvalid"];
        }
        if (errors.Count > 0)
            return Result<CreatedDocumentDto>.ValidationFailure(errors);
        if (request.Lines.All(l => l.Quantity == 0))
            return Result<CreatedDocumentDto>.FailureKey("Transfer.NothingApproved");

        var decided = await approvals.ApproveWithAsync(
            found.Data.ApprovalId,
            ApprovalType.StockTransfer,
            new ApprovedQuantities(request.Lines.ToDictionary(l => l.ProductId!.Value, l => l.Quantity!.Value)),
            cancellationToken);
        if (!decided.IsSuccess)
            return Result<CreatedDocumentDto>.FailureFrom(decided);

        var made = await context.StockTransferRequests
            .Where(r => r.Id == id)
            .Select(r => new CreatedDocumentDto(r.StockTransfer!.Id, r.StockTransfer.Number))
            .SingleAsync(cancellationToken);
        var result = Result<CreatedDocumentDto>.SuccessKey("Transfer.Created", made);
        result.MessageArgs = [made.Number];
        return result;
    }

    private bool CanTransferAtOnce(string? keeperUserId, string userId)
        => TransferApprovalRules.CanTransferAtOnce(keeperUserId, userId, currentUser.HasPermission(InventoryPermissions.TransfersApprove));
}
