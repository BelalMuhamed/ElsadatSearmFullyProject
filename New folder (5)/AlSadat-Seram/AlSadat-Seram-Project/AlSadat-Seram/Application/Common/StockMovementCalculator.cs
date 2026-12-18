namespace Application.Common;

/// <summary>
/// The weighted average cost (contract M4 §1.7). One formula for every incoming movement — purchase,
/// transfer, return, count, opening balance — because inventory's value is built on it.
/// </summary>
public static class StockMovementCalculator
{
    /// <summary>The average cost after <paramref name="incomingQuantity"/> comes in at <paramref name="incomingUnitCost"/>.</summary>
    /// <param name="currentQuantity">The balance before; at zero the incoming cost becomes the average.</param>
    /// <param name="currentAvgCost">The average before; ignored when the balance is zero.</param>
    /// <param name="incomingQuantity">Above zero; the ledger checks it.</param>
    /// <param name="incomingUnitCost">The cost of each incoming unit.</param>
    public static decimal AverageCostAfter(decimal currentQuantity, decimal currentAvgCost, decimal incomingQuantity, decimal incomingUnitCost)
        => currentQuantity <= 0
            ? incomingUnitCost
            : (currentQuantity * currentAvgCost + incomingQuantity * incomingUnitCost) / (currentQuantity + incomingQuantity);
}
