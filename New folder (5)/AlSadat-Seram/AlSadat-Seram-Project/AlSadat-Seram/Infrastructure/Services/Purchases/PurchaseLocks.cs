using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Purchases;

/// <summary>Locks one purchase invoice until the caller's transaction ends, so confirming, cancelling and asking to cancel wait for each other.</summary>
internal static class PurchaseLocks
{
    public static async Task InvoiceAsync(AppDbContext context, int id, CancellationToken cancellationToken)
    {
        if (context.Database.CurrentTransaction is null)
            throw new InvalidOperationException("A purchase invoice lock needs an open transaction.");
        await context.Database
            .SqlQuery<int>($"SELECT [Id] AS [Value] FROM [dbo].[PurchaseInvoices] WITH (UPDLOCK, HOLDLOCK, ROWLOCK) WHERE [Id] = {id}")
            .ToListAsync(cancellationToken);
    }
}
