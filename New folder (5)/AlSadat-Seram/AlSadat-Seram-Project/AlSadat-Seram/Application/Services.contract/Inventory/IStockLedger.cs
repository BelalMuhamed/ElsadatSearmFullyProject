using Application.DTOs.Inventory;
using Domain.Common;

namespace Application.Services.contract.Inventory;

/// <summary>
/// The only writer of <c>Stock</c> (contract M4 §1.7): every change of a balance or an average cost
/// goes through here and writes its <c>StockMovements</c> row. It runs inside the caller's
/// transaction (the one that saves the document and its journal entry) and never commits; it moves
/// quantities only — the document posts its own entry with the costs it gets back.
/// </summary>
public interface IStockLedger
{
    /// <summary>
    /// Applies <paramref name="batch"/> line by line. In: the weighted average takes the line's cost
    /// (the cost itself when the balance was zero or less). Out: always at the current average,
    /// which doesn't change. A line that takes a balance below its product's minimum notifies the
    /// warehouse keeper (or the <c>Inventory.Warehouses.Update</c> holders) once per drop.
    /// </summary>
    /// <param name="batch">The document's movements.</param>
    /// <param name="cancellationToken">Cancels the database calls.</param>
    /// <returns>
    /// One result per line, or 409 <c>Warehouse.Inactive</c>, <c>Warehouse.Counting</c> (any
    /// movement but a count difference, D127), <c>Stock.InsufficientQuantity</c>; 404
    /// <c>Warehouse.NotFound</c> / <c>Product.NotFound</c>. Nothing is saved on a failure.
    /// </returns>
    /// <exception cref="ArgumentException">An empty batch, a zero quantity, or an incoming line without a cost ≥ 0.</exception>
    /// <exception cref="InvalidOperationException">No transaction is open.</exception>
    /// <remarks>A stale <c>Stock</c> row ends in <c>DbUpdateConcurrencyException</c> → 409 (D33).</remarks>
    Task<Result<IReadOnlyList<StockMovementResult>>> ApplyAsync(StockMovementBatch batch, CancellationToken cancellationToken = default);
}
