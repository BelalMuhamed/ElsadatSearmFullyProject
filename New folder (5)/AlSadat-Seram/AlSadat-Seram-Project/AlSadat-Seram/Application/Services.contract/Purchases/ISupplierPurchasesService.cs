using Application.DTOs.Purchases;
using Domain.Common;

namespace Application.Services.contract.Purchases;

/// <summary>What was bought from the suppliers, for their list and file (contract M6 §2.9).</summary>
public interface ISupplierPurchasesService
{
    /// <summary>The summary of one supplier. 404 <c>Supplier.NotFound</c>.</summary>
    Task<Result<SupplierPurchasesSummaryDto>> SummaryAsync(int supplierId, CancellationToken cancellationToken = default);

    /// <summary>The purchases of a page of suppliers, in two queries whatever its size. A supplier without invoices is absent.</summary>
    Task<IReadOnlyDictionary<int, SupplierPurchasesRowDto>> RowsAsync(IReadOnlyCollection<int> supplierIds, CancellationToken cancellationToken = default);
}
