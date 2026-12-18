using Application.Common;
using Application.DTOs.Inventory;
using Application.DTOs.Notifications;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Inventory;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Notifications;
using Domain.Common;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Net;

namespace Infrastructure.Services.Inventory;

/// <summary>
/// Moves stock and writes the ledger (contract M4 §1.6–§1.7). Works on the scoped
/// <see cref="AppDbContext"/>, so the caller's transaction covers the balances, the movements, the
/// low-stock notifications and the document.
/// </summary>
public sealed class StockLedger(
    AppDbContext context,
    ICurrentUserService currentUser,
    INotificationPublisher notifications,
    ILocalizationService localization,
    TimeProvider timeProvider) : IStockLedger
{
    private const string QuantityFormat = "0.###";

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<StockMovementResult>>> ApplyAsync(
        StockMovementBatch batch, CancellationToken cancellationToken = default)
    {
        EnsureValid(batch);
        if (context.Database.CurrentTransaction is null)
            throw new InvalidOperationException("IStockLedger runs inside the caller's transaction (M4 §1.7).");

        var warehouseIds = batch.Lines.Select(l => l.WarehouseId).Distinct().ToList();
        var productIds = batch.Lines.Select(l => l.ProductId).Distinct().ToList();

        // Before reading the status: a count can't start, nor the warehouse close, until this commits (D135).
        await WarehouseLocks.SharedAsync(context, warehouseIds, cancellationToken);
        var warehouses = await context.Warehouses
            .AsNoTracking()
            .Where(w => warehouseIds.Contains(w.Id))
            .Select(w => new WarehouseInfo(w.Id, w.NameAr, w.NameEn, w.Status, w.KeeperUserId,
                context.StockCounts.Where(c => c.WarehouseId == w.Id && c.Status == StockCountStatus.InProgress).Select(c => c.Number).FirstOrDefault()))
            .ToDictionaryAsync(w => w.Id, cancellationToken);
        if (warehouses.Count != warehouseIds.Count)
            return Result<IReadOnlyList<StockMovementResult>>.FailureKey("Warehouse.NotFound", HttpStatusCode.NotFound);

        var products = await context.Products
            .AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .Select(p => new ProductInfo(p.Id, p.NameAr, p.NameEn, p.MinStockPerWarehouse))
            .ToDictionaryAsync(p => p.Id, cancellationToken);
        if (products.Count != productIds.Count)
            return Result<IReadOnlyList<StockMovementResult>>.FailureKey("Product.NotFound", HttpStatusCode.NotFound);

        var stocks = await context.Stocks
            .Where(s => warehouseIds.Contains(s.WarehouseId) && productIds.Contains(s.ProductId))
            .ToDictionaryAsync(s => (s.WarehouseId, s.ProductId), cancellationToken);

        // Every line is checked first, on running balances, so a refused batch leaves nothing changed.
        var refusal = Refusal(batch.Lines, warehouses, products, stocks, localization.CurrentLanguage);
        if (refusal is not null)
            return refusal;

        var userId = currentUser.UserId;
        var userName = userId is null
            ? null
            : await context.Users.Where(u => u.Id == userId).Select(u => u.FullName).FirstOrDefaultAsync(cancellationToken);
        var now = timeProvider.GetUtcNow().UtcDateTime;

        var results = new List<StockMovementResult>(batch.Lines.Count);
        var dropped = new List<(ProductInfo Product, WarehouseInfo Warehouse)>();

        foreach (var line in batch.Lines)
        {
            stocks.TryGetValue((line.WarehouseId, line.ProductId), out var stock);
            var before = stock?.Quantity ?? 0m;
            decimal unitCost;

            if (line.Quantity > 0)
            {
                unitCost = line.UnitCost!.Value;
                if (stock is null)
                {
                    stock = new Stock { WarehouseId = line.WarehouseId, ProductId = line.ProductId };
                    context.Stocks.Add(stock);
                    stocks[(line.WarehouseId, line.ProductId)] = stock;
                }

                stock.AvgCost = StockMovementCalculator.ComputeNewDestinationAvgCost(before, stock.AvgCost, line.Quantity, unitCost);
                stock.Quantity = before + line.Quantity;
            }
            else
            {
                // Out always leaves at the current average, which doesn't change (M4 §1.7).
                unitCost = stock!.AvgCost;
                stock.Quantity = before + line.Quantity;
                if (batch.AlertLowStock && StockLevels.DroppedBelowMinimum(before, stock.Quantity, products[line.ProductId].MinStock))
                    dropped.Add((products[line.ProductId], warehouses[line.WarehouseId]));
            }

            context.StockMovements.Add(new StockMovement
            {
                ProductId = line.ProductId,
                WarehouseId = line.WarehouseId,
                Type = line.Type,
                Quantity = line.Quantity,
                UnitCost = unitCost,
                BalanceAfter = stock.Quantity,
                AvgCostAfter = stock.AvgCost,
                SourceType = batch.SourceType,
                SourceId = batch.SourceId,
                SourceNumber = batch.SourceNumber,
                CounterpartWarehouseId = line.CounterpartWarehouseId,
                OccurredAt = now,
                CreatedByUserId = userId,
                CreatedByName = userName
            });
            results.Add(new StockMovementResult(line.ProductId, line.WarehouseId, unitCost, stock.Quantity));
        }

        await context.SaveChangesAsync(cancellationToken);
        await NotifyLowStockAsync(dropped, stocks, cancellationToken);
        return Result<IReadOnlyList<StockMovementResult>>.Success(results);
    }

    /// <summary>The first line the ledger refuses (D127, M4 §1.7), checked on running balances; null when all pass.</summary>
    private static Result<IReadOnlyList<StockMovementResult>>? Refusal(
        IReadOnlyList<StockMovementLine> lines,
        Dictionary<int, WarehouseInfo> warehouses,
        Dictionary<int, ProductInfo> products,
        Dictionary<(int WarehouseId, int ProductId), Stock> stocks,
        string? language)
    {
        var balances = new Dictionary<(int, int), decimal>();
        foreach (var line in lines)
        {
            var warehouse = warehouses[line.WarehouseId];
            // D127: a running count freezes the warehouse; only the count's own approval moves it.
            var isCountApproval = warehouse.Status == WarehouseStatus.Counting && line.Type == StockMovementType.CountDifference;
            if (!isCountApproval && WarehouseRefusals.Of(warehouse.Status, warehouse.Name(language), warehouse.CountNumber) is { } refusal)
                return Failure(refusal.Key, refusal.Args);

            var key = (line.WarehouseId, line.ProductId);
            if (!balances.TryGetValue(key, out var balance))
                balance = stocks.TryGetValue(key, out var stock) ? stock.Quantity : 0m;

            if (line.Quantity < 0 && balance + line.Quantity < 0)
                return Failure("Stock.InsufficientQuantity",
                    products[line.ProductId].Name(language), warehouse.Name(language), FormatQuantity(balance));

            balances[key] = balance + line.Quantity;
        }

        return null;
    }

    private static void EnsureValid(StockMovementBatch batch)
    {
        ArgumentNullException.ThrowIfNull(batch);
        ArgumentException.ThrowIfNullOrWhiteSpace(batch.SourceNumber);
        if (batch.SourceNumber.Length > StockMovement.SourceNumberMaxLength)
            throw new ArgumentException($"A source number has at most {StockMovement.SourceNumberMaxLength} characters.", nameof(batch));
        if (batch.Lines is not { Count: > 0 })
            throw new ArgumentException("A stock movement batch needs at least one line.", nameof(batch));

        foreach (var line in batch.Lines)
        {
            if (line.Quantity == 0)
                throw new ArgumentException("A stock movement can't be zero.", nameof(batch));
            if (line.Quantity > 0 && line.UnitCost is not >= 0)
                throw new ArgumentException("An incoming stock movement needs a unit cost of zero or more.", nameof(batch));
        }
    }

    /// <summary>One notification per (product, warehouse) that dropped, to its keeper or the warehouse editors.</summary>
    private async Task NotifyLowStockAsync(
        List<(ProductInfo Product, WarehouseInfo Warehouse)> dropped,
        Dictionary<(int WarehouseId, int ProductId), Stock> stocks,
        CancellationToken cancellationToken)
    {
        foreach (var (product, warehouse) in dropped.DistinctBy(d => (d.Product.Id, d.Warehouse.Id)))
        {
            var left = stocks[(warehouse.Id, product.Id)].Quantity;
            var message = new NotificationMessage(
                NotificationType.StockLow,
                "Notification.StockLow",
                [NotificationArg.Of(product.NameAr), NotificationArg.Of(warehouse.NameAr), NotificationArg.Of(FormatQuantity(left))],
                NotificationLinks.Product,
                product.Id.ToString(CultureInfo.InvariantCulture));

            if (warehouse.KeeperUserId is { } keeperId)
                await notifications.PublishAsync(message, [keeperId], cancellationToken);
            else
                await notifications.PublishToPermissionAsync(message, InventoryPermissions.WarehousesUpdate, cancellationToken: cancellationToken);
        }
    }

    private static string FormatQuantity(decimal quantity) => quantity.ToString(QuantityFormat, CultureInfo.InvariantCulture);

    private static Result<IReadOnlyList<StockMovementResult>> Failure(string key, params object[] args)
        => Result<IReadOnlyList<StockMovementResult>>.FailureKey(key, HttpStatusCode.Conflict, args);

    private sealed record WarehouseInfo(int Id, string NameAr, string? NameEn, WarehouseStatus Status, string? KeeperUserId, string? CountNumber)
    {
        public string Name(string? language) => LocalizedNames.Pick(NameAr, NameEn, language);
    }

    private sealed record ProductInfo(int Id, string NameAr, string? NameEn, decimal MinStock)
    {
        public string Name(string? language) => LocalizedNames.Pick(NameAr, NameEn, language);
    }
}
