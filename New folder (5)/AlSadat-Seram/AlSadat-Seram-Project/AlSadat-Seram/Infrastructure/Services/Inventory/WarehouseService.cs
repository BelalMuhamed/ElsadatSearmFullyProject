using Application.Common;
using Application.DTOs.Authorization;
using Application.DTOs.Inventory;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Inventory;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Infrastructure.Services.Inventory;

/// <inheritdoc cref="IWarehouseService" />
public sealed class WarehouseService(
    AppDbContext context,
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
                w.KeeperUserId,
                KeeperName = w.Keeper == null ? null : w.Keeper.FullName,
                ProductCount = context.Stocks.Count(s => s.WarehouseId == w.Id && s.Quantity > 0),
                TotalValue = context.Stocks.Where(s => s.WarehouseId == w.Id && s.Quantity > 0)
                    .Sum(s => (decimal?)(s.Quantity * s.AvgCost)) ?? 0
            })
            .ToListAsync(cancellationToken);

        var showCost = currentUser.HasPermission(InventoryPermissions.StockViewCost);
        IReadOnlyList<WarehouseDto> list = rows
            .Select(w => new WarehouseDto(
                w.Id,
                LocalizedNames.Pick(w.NameAr, w.NameEn, language),
                w.NameAr,
                w.NameEn,
                w.IsDefault,
                w.Status.ToString(),
                w.KeeperUserId is null ? null : new WarehouseKeeperDto(w.KeeperUserId, w.KeeperName ?? string.Empty),
                w.ProductCount,
                showCost ? w.TotalValue : null))
            .ToList();
        return Result<IReadOnlyList<WarehouseDto>>.Success(list, HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> AddAsync(SaveWarehouseRequest request, CancellationToken cancellationToken = default)
    {
        if (await NameExistsAsync(request.NameAr, exceptId: null, cancellationToken))
            return Result<CreatedIdDto>.FailureKey(NameTaken, HttpStatusCode.Conflict);
        var keeperId = Blank(request.KeeperUserId);
        if (keeperId is not null && !await CanKeepAsync(keeperId, cancellationToken))
            return Result<CreatedIdDto>.FailureKey(InvalidKeeper, HttpStatusCode.BadRequest);

        var oldDefault = await context.Warehouses.FirstOrDefaultAsync(w => w.IsDefault, cancellationToken);
        // The first warehouse is always the default (contract M4 §1.4).
        var makeDefault = request.IsDefault || oldDefault is null;

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (makeDefault && oldDefault is not null)
            await UnsetDefaultAsync(oldDefault, cancellationToken);

        var warehouse = new Warehouse { KeeperUserId = keeperId, IsDefault = makeDefault };
        LocalizedNames.Apply(warehouse, request.NameAr, request.NameEn);
        context.Warehouses.Add(warehouse);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey(Saved, new CreatedIdDto(warehouse.Id), HttpStatusCode.Created);
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> UpdateAsync(int id, SaveWarehouseRequest request, CancellationToken cancellationToken = default)
    {
        var warehouse = await context.Warehouses.FirstOrDefaultAsync(w => w.Id == id, cancellationToken);
        if (warehouse is null)
            return Result<CreatedIdDto>.FailureKey(NotFound, HttpStatusCode.NotFound);
        if (await NameExistsAsync(request.NameAr, exceptId: id, cancellationToken))
            return Result<CreatedIdDto>.FailureKey(NameTaken, HttpStatusCode.Conflict);

        var keeperId = Blank(request.KeeperUserId);
        // A keeper suspended after being set doesn't block renaming the warehouse; only a new keeper is checked.
        if (keeperId is not null && keeperId != warehouse.KeeperUserId && !await CanKeepAsync(keeperId, cancellationToken))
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
        warehouse.KeeperUserId = keeperId;
        warehouse.IsDefault = request.IsDefault;
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey(Saved, new CreatedIdDto(id));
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

    /// <summary>True for an active, not deleted user who is not a customer or a plumber.</summary>
    private Task<bool> CanKeepAsync(string userId, CancellationToken cancellationToken)
        => context.Users.AnyAsync(u => u.Id == userId
            && !u.IsDeleted
            && u.Status == UserStatus.Active
            && u.UserType != UserType.Customer
            && u.UserType != UserType.Plumber, cancellationToken);

    private Task<bool> NameExistsAsync(string nameAr, int? exceptId, CancellationToken cancellationToken)
    {
        var name = nameAr.Trim();
        return context.Warehouses.AnyAsync(w => w.NameAr == name && w.Id != exceptId, cancellationToken);
    }

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
