using Domain.Entities.Loyalty;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Data.Interceptors;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace Application.UnitTests.Loyalty;

/// <summary>
/// The points ledger is append-only but for settling a pending entry once (M5 §1.6). A second interceptor
/// ends the save right after the guard, so no test reaches a database.
/// </summary>
public class LoyaltyLedgerGuardTests
{
    private static AppDbContext NewContext() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseSqlServer("Server=unused.invalid;Database=none;Connect Timeout=1")
        .AddInterceptors(new LoyaltyLedgerGuardInterceptor(), new StopBeforeDatabase())
        .Options);

    private static LoyaltyLedgerEntry Attach(AppDbContext context, LoyaltyEntryStatus status)
    {
        var entry = new LoyaltyLedgerEntry
        {
            Id = 7, WalletId = 1, Reason = LoyaltyReason.InvoiceConfirmed, Points = 10, Status = status, SourceNumber = "INV-0001"
        };
        context.Attach(entry);
        return entry;
    }

    [Fact]
    public async Task Deleting_an_entry_is_refused()
    {
        await using var context = NewContext();
        context.Remove(Attach(context, LoyaltyEntryStatus.Pending));
        await Assert.ThrowsAsync<InvalidOperationException>(() => context.SaveChangesAsync());
    }

    [Theory]
    [InlineData(LoyaltyEntryStatus.Posted)]
    [InlineData(LoyaltyEntryStatus.Cancelled)]
    public async Task A_settled_entry_never_changes(LoyaltyEntryStatus status)
    {
        await using var context = NewContext();
        Attach(context, status).Status = LoyaltyEntryStatus.Pending;
        await Assert.ThrowsAsync<InvalidOperationException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task Settling_can_not_change_the_points()
    {
        await using var context = NewContext();
        var entry = Attach(context, LoyaltyEntryStatus.Pending);
        entry.Status = LoyaltyEntryStatus.Posted;
        entry.Points = 11;
        await Assert.ThrowsAsync<InvalidOperationException>(() => context.SaveChangesAsync());
    }

    [Theory]
    [InlineData(LoyaltyEntryStatus.Posted)]
    [InlineData(LoyaltyEntryStatus.Cancelled)]
    public async Task A_pending_entry_is_settled_once(LoyaltyEntryStatus status)
    {
        await using var context = NewContext();
        var entry = Attach(context, LoyaltyEntryStatus.Pending);
        entry.Status = status;
        entry.BalanceAfter = status == LoyaltyEntryStatus.Posted ? 30 : null;
        entry.SettledAt = DateTime.UtcNow;
        Assert.Equal(0, await context.SaveChangesAsync());
    }

    private sealed class StopBeforeDatabase : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
            => ValueTask.FromResult(InterceptionResult<int>.SuppressWithResult(0));
    }
}
