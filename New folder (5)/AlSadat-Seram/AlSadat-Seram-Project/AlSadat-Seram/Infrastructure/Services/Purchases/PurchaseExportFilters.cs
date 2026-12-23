using Application.Common;
using Application.DTOs.Export;
using Application.Services.contract.LocalizationService;
using Infrastructure.Data;
using Infrastructure.Services.Parties;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace Infrastructure.Services.Purchases;

/// <summary>The filters printed above an export of the invoices or of the returns, which have the same ones.</summary>
internal static class PurchaseExportFilters
{
    private const string DateFormat = "yyyy-MM-dd";

    /// <param name="context">The database, for the names behind the ids.</param>
    /// <param name="localization">The labels.</param>
    /// <param name="search">The search text.</param>
    /// <param name="status">The picked status, already translated.</param>
    /// <param name="supplierId">The picked supplier.</param>
    /// <param name="warehouseId">The picked warehouse.</param>
    /// <param name="from">The first day.</param>
    /// <param name="to">The last day.</param>
    /// <param name="cancellationToken">Cancels the queries.</param>
    public static async Task<IReadOnlyList<ExportFilter>> ListAsync(
        AppDbContext context, ILocalizationService localization,
        string? search, string? status, int? supplierId, int? warehouseId, DateOnly? from, DateOnly? to, CancellationToken cancellationToken)
    {
        var list = new List<ExportFilter>();
        void Add(string labelKey, string value) => list.Add(new ExportFilter(localization.Resolve(labelKey), value));

        if (PartyQueries.Clean(search) is { } term)
            Add("Parties.Filter.Search", term);
        if (status is not null)
            Add("Purchases.Column.status", status);
        if (supplierId is not null
            && await context.Suppliers.Where(s => s.Id == supplierId).Select(s => s.Name).FirstOrDefaultAsync(cancellationToken) is { } supplier)
            Add("Purchases.Column.supplier", supplier);
        if (warehouseId is not null
            && await context.Warehouses.Where(w => w.Id == warehouseId).Select(w => new { w.NameAr, w.NameEn })
                .FirstOrDefaultAsync(cancellationToken) is { } warehouse)
            Add("Purchases.Filter.Warehouse", LocalizedNames.Pick(warehouse.NameAr, warehouse.NameEn, localization.CurrentLanguage));
        if (from is { } first)
            Add("ChangeLog.Filter.From", first.ToString(DateFormat, CultureInfo.InvariantCulture));
        if (to is { } last)
            Add("ChangeLog.Filter.To", last.ToString(DateFormat, CultureInfo.InvariantCulture));
        return list;
    }
}
