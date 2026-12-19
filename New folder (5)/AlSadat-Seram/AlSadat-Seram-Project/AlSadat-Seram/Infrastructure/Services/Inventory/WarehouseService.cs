using Application.Common;
using Application.DTOs.Audit;
using Application.DTOs.Authorization;
using Application.DTOs.Inventory;
using Application.DTOs.Settings;
using Application.Services.contract.AuditTrail;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Inventory;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Net;

namespace Infrastructure.Services.Inventory;

/// <inheritdoc cref="IWarehouseService" />
public sealed class WarehouseService(
    AppDbContext context,
    IStockTransferService transfers,
    IAuditTrail auditTrail,
    ICurrentUserService currentUser,
    ILocalizationService localization) : IWarehouseService
{
    private const string NotFound = "Warehouse.NotFound";
    private const string NameTaken = "Warehouse.NameTaken";
    private const string InvalidKeeper = "Warehouse.InvalidKeeper";
    private const string Saved = "Warehouse.Saved";

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<WarehouseDto>>> ListAsync(WarehouseListQuery query, CancellationToken cancellationToken = default)
    {
        var language = localization.CurrentLanguage;
        var warehouses = context.Warehouses.AsNoTracking();
        if (!query.IncludeInactive)
            warehouses = warehouses.Where(w => w.Status != WarehouseStatus.Inactive);

        var rows = await warehouses
            .OrderByDescending(w => w.IsDefault)
            .ThenBy(LocalizedNames.Selector<Warehouse>(language))
            .Select(w => new
            {
                w.Id,
                w.NameAr,
                w.NameEn,
                w.IsDefault,
                w.Status,
                Keepers = w.Keepers.OrderBy(k => k.User.FullName).Select(k => new WarehouseKeeperDto(k.UserId, k.User.FullName)).ToList(),
                ProductCount = context.Stocks.Count(s => s.WarehouseId == w.Id && s.Quantity > 0),
                TotalValue = context.Stocks.Where(s => s.WarehouseId == w.Id && s.Quantity > 0)
                    .Sum(s => (decimal?)(s.Quantity * s.AvgCost)) ?? 0,
                RunningCount = context.StockCounts
                    .Where(c => c.WarehouseId == w.Id && c.Status == StockCountStatus.InProgress)
                    .Select(c => new { c.Id, c.Number })
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

        var showCost = currentUser.HasPermission(InventoryPermissions.StockViewCost);
        IReadOnlyList<WarehouseDto> list = rows
            .Select(w => (Row: w, Name: LocalizedNames.Pick(w.NameAr, w.NameEn, language)))
            .Select(x => (x.Row, x.Name, Blocked: DeactivateRefusal(x.Row.Status, x.Row.IsDefault, x.Name, x.Row.RunningCount?.Number)))
            .Select(x => new WarehouseDto(
                x.Row.Id,
                x.Name,
                x.Row.NameAr,
                x.Row.NameEn,
                x.Row.IsDefault,
                x.Row.Status.ToString(),
                x.Row.Keepers,
                x.Row.ProductCount,
                showCost ? x.Row.TotalValue : null,
                x.Row.RunningCount?.Id,
                x.Blocked is null,
                x.Blocked is { } blocked ? localization.Resolve(blocked.Key, blocked.Args) : null))
            .ToList();
        return Result<IReadOnlyList<WarehouseDto>>.Success(list, HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> AddAsync(SaveWarehouseRequest request, CancellationToken cancellationToken = default)
    {
        if (await NameExistsAsync(request.NameAr, exceptId: null, cancellationToken))
            return Result<CreatedIdDto>.FailureKey(NameTaken, HttpStatusCode.Conflict);
        var keeperIds = request.KeeperUserIds.Distinct().ToList();
        if (!await CanKeepAsync(keeperIds, cancellationToken))
            return Result<CreatedIdDto>.FailureKey(InvalidKeeper, HttpStatusCode.BadRequest);

        var oldDefault = await context.Warehouses.FirstOrDefaultAsync(w => w.IsDefault, cancellationToken);
        // The first warehouse is always the default (contract M4 §1.4).
        var makeDefault = request.IsDefault || oldDefault is null;

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (makeDefault && oldDefault is not null)
            await UnsetDefaultAsync(oldDefault, cancellationToken);

        var warehouse = new Warehouse { IsDefault = makeDefault };
        LocalizedNames.Apply(warehouse, request.NameAr, request.NameEn);
        context.Warehouses.Add(warehouse);
        await context.SaveChangesAsync(cancellationToken);
        if (keeperIds.Count > 0)
        {
            await SetKeepersAsync(warehouse, keeperIds, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey(Saved, new CreatedIdDto(warehouse.Id), HttpStatusCode.Created);
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> UpdateAsync(int id, SaveWarehouseRequest request, CancellationToken cancellationToken = default)
    {
        var warehouse = await context.Warehouses.Include(w => w.Keepers).FirstOrDefaultAsync(w => w.Id == id, cancellationToken);
        if (warehouse is null)
            return Result<CreatedIdDto>.FailureKey(NotFound, HttpStatusCode.NotFound);
        if (await NameExistsAsync(request.NameAr, exceptId: id, cancellationToken))
            return Result<CreatedIdDto>.FailureKey(NameTaken, HttpStatusCode.Conflict);

        var keeperIds = request.KeeperUserIds.Distinct().ToList();
        // A keeper suspended after being set doesn't block renaming the warehouse; only the added ones are checked.
        if (!await CanKeepAsync([.. keeperIds.Except(warehouse.Keepers.Select(k => k.UserId))], cancellationToken))
            return Result<CreatedIdDto>.FailureKey(InvalidKeeper, HttpStatusCode.BadRequest);

        if (warehouse.IsDefault && !request.IsDefault)
            return Result<CreatedIdDto>.FailureKey("Warehouse.DefaultRequired", HttpStatusCode.Conflict);
        var becomesDefault = request.IsDefault && !warehouse.IsDefault;
        if (becomesDefault && warehouse.Status == WarehouseStatus.Inactive)
            return Result<CreatedIdDto>.FailureKey("Warehouse.Inactive", HttpStatusCode.Conflict,
                LocalizedNames.Pick(warehouse.NameAr, warehouse.NameEn, localization.CurrentLanguage));

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (becomesDefault && await context.Warehouses.FirstOrDefaultAsync(w => w.IsDefault, cancellationToken) is { } oldDefault)
            await UnsetDefaultAsync(oldDefault, cancellationToken);

        LocalizedNames.Apply(warehouse, request.NameAr, request.NameEn);
        await SetKeepersAsync(warehouse, keeperIds, cancellationToken);
        warehouse.IsDefault = request.IsDefault;
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey(Saved, new CreatedIdDto(id));
    }

    /// <inheritdoc />
    public async Task<Result<DeactivateWarehousePreviewDto>> DeactivatePreviewAsync(int id, CancellationToken cancellationToken = default)
    {
        var language = localization.CurrentLanguage;
        var warehouse = await context.Warehouses
            .AsNoTracking()
            .Where(w => w.Id == id)
            .Select(w => new
            {
                w.NameAr,
                w.NameEn,
                w.Status,
                w.IsDefault,
                KeeperNames = w.Keepers.OrderBy(k => k.User.FullName).Select(k => k.User.FullName).ToList(),
                CountNumber = context.StockCounts.Where(c => c.WarehouseId == w.Id && c.Status == StockCountStatus.InProgress).Select(c => c.Number).FirstOrDefault()
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (warehouse is null)
            return Result<DeactivateWarehousePreviewDto>.FailureKey(NotFound, HttpStatusCode.NotFound);
        if (DeactivateRefusal(warehouse.Status, warehouse.IsDefault, LocalizedNames.Pick(warehouse.NameAr, warehouse.NameEn, language), warehouse.CountNumber) is { } refusal)
            return Result<DeactivateWarehousePreviewDto>.FailureKey(refusal.Key, HttpStatusCode.Conflict, refusal.Args);

        var held = await context.Stocks
            .AsNoTracking()
            .Where(s => s.WarehouseId == id && s.Quantity > 0)
            .GroupBy(_ => 1)
            .Select(g => new { Count = g.Count(), Quantity = g.Sum(s => s.Quantity), Value = g.Sum(s => s.Quantity * s.AvgCost) })
            .FirstOrDefaultAsync(cancellationToken);
        var targets = await context.Warehouses
            .AsNoTracking()
            .Where(w => w.Status == WarehouseStatus.Active && w.Id != id)
            .OrderByDescending(w => w.IsDefault)
            .ThenBy(LocalizedNames.Selector<Warehouse>(language))
            .Select(w => new { w.Id, w.NameAr, w.NameEn })
            .ToListAsync(cancellationToken);

        return Result<DeactivateWarehousePreviewDto>.Success(new DeactivateWarehousePreviewDto(
            held?.Count ?? 0,
            held?.Quantity ?? 0,
            currentUser.HasPermission(InventoryPermissions.StockViewCost) ? held?.Value ?? 0 : null,
            warehouse.KeeperNames,
            [.. targets.Select(w => new LookupDto(w.Id, LocalizedNames.Pick(w.NameAr, w.NameEn, language)))]));
    }

    /// <inheritdoc />
    public async Task<Result<DeactivatedWarehouseDto>> DeactivateAsync(int id, DeactivateWarehouseRequest request, CancellationToken cancellationToken = default)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        // Waits for the running movements of both warehouses, so nothing is left behind (D135).
        await WarehouseLocks.ExclusiveAsync(context, request.TargetWarehouseId is { } lockId ? [id, lockId] : [id], cancellationToken);

        var warehouse = await context.Warehouses.Include(w => w.Keepers).FirstOrDefaultAsync(w => w.Id == id, cancellationToken);
        if (warehouse is null)
            return Result<DeactivatedWarehouseDto>.FailureKey(NotFound, HttpStatusCode.NotFound);
        var name = LocalizedNames.Pick(warehouse.NameAr, warehouse.NameEn, localization.CurrentLanguage);
        var countNumber = await context.StockCounts.RunningNumberAsync(id, cancellationToken);
        if (DeactivateRefusal(warehouse.Status, warehouse.IsDefault, name, countNumber) is { } refusal)
            return Result<DeactivatedWarehouseDto>.FailureKey(refusal.Key, HttpStatusCode.Conflict, refusal.Args);

        var lines = await context.Stocks
            .AsNoTracking()
            .Where(s => s.WarehouseId == id && s.Quantity > 0)
            .OrderBy(s => s.ProductId)
            .Select(s => new StockTransferDraftLine(s.ProductId, s.Quantity))
            .ToListAsync(cancellationToken);

        CreatedDocumentDto? transfer = null;
        if (lines.Count > 0)
        {
            if (request.TargetWarehouseId is not { } targetId)
                return Result<DeactivatedWarehouseDto>.FailureKey("Warehouse.TargetRequired", HttpStatusCode.Conflict);
            var targetStatus = await context.Warehouses.Where(w => w.Id == targetId).Select(w => (WarehouseStatus?)w.Status).FirstOrDefaultAsync(cancellationToken);
            if (targetId != id && targetStatus is not null and not WarehouseStatus.Active)
                return Result<DeactivatedWarehouseDto>.FailureKey("Warehouse.TargetInactive", HttpStatusCode.Conflict);

            var moved = await transfers.TransferAsync(
                new StockTransferDraft(id, targetId, TransferReason.WarehouseClosing, Note: null, lines), cancellationToken);
            if (!moved.IsSuccess)
                return Result<DeactivatedWarehouseDto>.FailureFrom(moved);
            transfer = moved.Data;
        }

        warehouse.Status = WarehouseStatus.Inactive;
        await SetKeepersAsync(warehouse, [], cancellationToken);
        RecordEvent("Audit.WarehouseDeactivated", warehouse, transfer?.Number);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var result = Result<DeactivatedWarehouseDto>.SuccessKey(
            transfer is null ? "Warehouse.DeactivatedEmpty" : "Warehouse.Deactivated",
            new DeactivatedWarehouseDto(transfer?.Id, transfer?.Number));
        if (transfer is not null)
            result.MessageArgs = [transfer.Number];
        return result;
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> ActivateAsync(int id, CancellationToken cancellationToken = default)
    {
        var warehouse = await context.Warehouses.FirstOrDefaultAsync(w => w.Id == id, cancellationToken);
        if (warehouse is null)
            return Result<CreatedIdDto>.FailureKey(NotFound, HttpStatusCode.NotFound);

        if (warehouse.Status == WarehouseStatus.Inactive)
        {
            warehouse.Status = WarehouseStatus.Active;
            RecordEvent("Audit.WarehouseActivated", warehouse, note: null);
            await context.SaveChangesAsync(cancellationToken);
        }

        return Result<CreatedIdDto>.SuccessKey("Warehouse.Activated", new CreatedIdDto(id));
    }

    /// <summary>Why the warehouse can't be deactivated, whatever it holds; null when it can.</summary>
    private static Refusal? DeactivateRefusal(WarehouseStatus status, bool isDefault, string name, string? countNumber)
        => WarehouseRefusals.Of(status, name, countNumber) ?? (isDefault ? new Refusal("Warehouse.IsDefault", []) : null);

    private void RecordEvent(string eventKey, Warehouse warehouse, string? note)
        => auditTrail.Record(new AuditEvent(
            AuditAreas.Inventory, eventKey, nameof(Warehouse), warehouse.Id.ToString(CultureInfo.InvariantCulture), warehouse.NameAr, note));

    /// <summary>
    /// Makes these the warehouse's only keepers on the caller's next save, and logs the names before and after.
    /// The warehouse row counts as changed, so two people changing its keepers together get a 409 (D33).
    /// </summary>
    private async Task SetKeepersAsync(Warehouse warehouse, IReadOnlyCollection<string> userIds, CancellationToken cancellationToken)
    {
        var before = warehouse.Keepers.Select(k => k.UserId).ToList();
        if (before.ToHashSet().SetEquals(userIds))
            return;

        var names = await context.Users
            .Where(u => before.Contains(u.Id) || userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.FullName, cancellationToken);
        context.WarehouseKeepers.RemoveRange(warehouse.Keepers.Where(k => !userIds.Contains(k.UserId)).ToList());
        context.WarehouseKeepers.AddRange(userIds.Except(before).Select(userId => new WarehouseKeeper { WarehouseId = warehouse.Id, UserId = userId }));
        context.Entry(warehouse).Property(w => w.UpdatedAt).IsModified = true;

        auditTrail.Record(new AuditEvent(
            AuditAreas.Inventory, "Audit.WarehouseKeepersChanged", nameof(Warehouse),
            warehouse.Id.ToString(CultureInfo.InvariantCulture), warehouse.NameAr,
            Changes: [new AuditFieldChange(nameof(Warehouse.Keepers), Names(before), Names(userIds))]));

        string? Names(IReadOnlyCollection<string> ids)
            => ids.Count == 0 ? null : string.Join("، ", ids.Select(id => names[id]).Order(StringComparer.Ordinal));
    }

    /// <summary>
    /// Saves the old default as not default before the new one is set, so the filtered unique index never
    /// sees two. Its row version stops two users moving the default at the same time (409).
    /// </summary>
    private async Task UnsetDefaultAsync(Warehouse oldDefault, CancellationToken cancellationToken)
    {
        oldDefault.IsDefault = false;
        await context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>True when each is an active, not deleted user who is not a customer or a plumber.</summary>
    private async Task<bool> CanKeepAsync(IReadOnlyCollection<string> userIds, CancellationToken cancellationToken)
        => userIds.Count == 0 || userIds.Count == await context.Users.CountAsync(u => userIds.Contains(u.Id)
            && !u.IsDeleted
            && u.Status == UserStatus.Active
            && u.UserType != UserType.Customer
            && u.UserType != UserType.Plumber, cancellationToken);

    private Task<bool> NameExistsAsync(string nameAr, int? exceptId, CancellationToken cancellationToken)
    {
        var name = nameAr.Trim();
        return context.Warehouses.AnyAsync(w => w.NameAr == name && w.Id != exceptId, cancellationToken);
    }
}
