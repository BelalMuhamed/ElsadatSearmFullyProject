namespace Application.DTOs.Purchases;

/// <summary>What we buy from a supplier, for their file (screen 29, contract M6 §2.9).</summary>
/// <param name="YearTotal">Confirmed invoices less confirmed returns since the first of January, with VAT. Null for a reader who may not see prices (D174).</param>
/// <param name="FirstPurchaseAt">The day of their first confirmed invoice; null when there is none.</param>
/// <param name="TopProducts">The most bought, less what went back, over all time.</param>
public sealed record SupplierPurchasesSummaryDto(decimal? YearTotal, DateOnly? FirstPurchaseAt, IReadOnlyList<SupplierTopProductDto> TopProducts);

/// <summary>A product we buy from them.</summary>
public sealed record SupplierTopProductDto(string Name, decimal Quantity);

/// <summary>A supplier's purchases in one row of the suppliers list.</summary>
/// <param name="Supplies">The product categories on their invoices, the most frequent first.</param>
/// <param name="LastInvoiceAt">The date of their latest invoice that isn't cancelled, a draft included.</param>
public sealed record SupplierPurchasesRowDto(IReadOnlyList<string> Supplies, DateOnly? LastInvoiceAt)
{
    /// <summary>A supplier without invoices.</summary>
    public static readonly SupplierPurchasesRowDto Empty = new([], null);
}
