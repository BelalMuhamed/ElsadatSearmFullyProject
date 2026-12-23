using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Purchases;

/// <summary>
/// Locks one purchase invoice until the caller's transaction ends, so everything that changes it or its returns
/// waits for the other: confirming, cancelling, and asking to cancel.
/// </summary>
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

    /// <summary>Locks the invoice of a return, as the two always change together. Nothing to lock when the return doesn't exist.</summary>
    public static async Task ReturnAsync(AppDbContext context, int returnId, CancellationToken cancellationToken)
    {
        var invoiceId = await context.PurchaseReturns
            .Where(r => r.Id == returnId)
            .Select(r => r.PurchaseInvoiceId)
            .FirstOrDefaultAsync(cancellationToken);
        await InvoiceAsync(context, invoiceId, cancellationToken);
    }
}
