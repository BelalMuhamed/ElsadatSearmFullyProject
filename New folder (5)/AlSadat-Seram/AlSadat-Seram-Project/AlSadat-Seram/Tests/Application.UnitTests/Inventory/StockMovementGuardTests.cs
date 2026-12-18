using Xunit;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Data.Interceptors;
using Microsoft.EntityFrameworkCore;

namespace Application.UnitTests.Inventory;

/// <summary>
/// The stock ledger is append-only (M4 §1.6). The guard runs before EF opens a connection, so the
/// context points at a server that doesn't exist and a refused save never reaches it.
/// </summary>
public class StockMovementGuardTests
{
    private static AppDbContext NewContext() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseSqlServer("Server=unused.invalid;Database=none;Connect Timeout=1")
        .AddInterceptors(new StockMovementGuardInterceptor())
        .Options);

    private static StockMovement Movement() => new()
    {
        Id = 7, ProductId = 1, WarehouseId = 1, Type = StockMovementType.Purchase,
        Quantity = 5, UnitCost = 10, BalanceAfter = 5, AvgCostAfter = 10, SourceNumber = "PO1"
    };

    [Fact]
    public async Task Changing_a_movement_is_refused()
    {
        await using var context = NewContext();
        context.Entry(Movement()).State = EntityState.Modified;

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => context.SaveChangesAsync());
        Assert.Contains("append-only", error.Message);
    }

    [Fact]
    public async Task Deleting_a_movement_is_refused()
    {
        await using var context = NewContext();
        context.Entry(Movement()).State = EntityState.Deleted;

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => context.SaveChangesAsync());
        Assert.Contains("append-only", error.Message);
    }
}
