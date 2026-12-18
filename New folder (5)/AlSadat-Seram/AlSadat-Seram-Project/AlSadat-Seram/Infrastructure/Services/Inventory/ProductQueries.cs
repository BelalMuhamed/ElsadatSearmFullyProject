using Application.Common;
using Domain.Entities;

namespace Infrastructure.Services.Inventory;

/// <summary>Product filters shared by the products list, its export and the stock matrix.</summary>
internal static class ProductQueries
{
    /// <summary>By a part of either name or the start of the code, and by category; empty filters are skipped.</summary>
    public static IQueryable<Products> Matching(this IQueryable<Products> products, string? search, int? categoryId)
    {
        if (search?.Trim() is { Length: > 0 } term)
        {
            var codeStart = ProductCodes.Normalize(term);
            products = products.Where(p => p.NameAr.Contains(term) || (p.NameEn != null && p.NameEn.Contains(term))
                                           || p.Code.StartsWith(codeStart));
        }

        return categoryId is { } category ? products.Where(p => p.CategoryId == category) : products;
    }
}
