using Application.Common;
using Application.DTOs.Inventory;
using Application.DTOs.Settings;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Inventory;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Infrastructure.Services.Inventory;

/// <inheritdoc cref="IInventoryLookupService" />
public sealed class InventoryLookupService(
    AppDbContext context,
    ICurrentUserService currentUser,
    ILocalizationService localization) : IInventoryLookupService
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<ProductLookupDto>>> ProductsAsync(ProductLookupQuery query, CancellationToken cancellationToken = default)
    {
        if (query.Purpose == ProductLookupPurpose.Transfer && query.WarehouseId is null)
            return Result<IReadOnlyList<ProductLookupDto>>.FailureKey("Common.Required", HttpStatusCode.BadRequest);

        var language = localization.CurrentLanguage;
        var en = LocalizedNames.IsEnglish(language);
        var warehouseId = query.WarehouseId;
        var includeId = query.IncludeId;
        var products = context.Products.AsNoTracking();
        products = query.Purpose switch
        {
            ProductLookupPurpose.Sale or ProductLookupPurpose.Purchase => products.Where(p => p.IsActive || p.Id == includeId),
            ProductLookupPurpose.Transfer => products.Where(p =>
                context.Stocks.Any(s => s.ProductId == p.Id && s.WarehouseId == warehouseId && s.Quantity > 0) || p.Id == includeId),
            _ => products
        };
        if (query.Search?.Trim() is { Length: > 0 } term)
        {
            var codeStart = ProductCodes.Normalize(term);
            products = products.Where(p => p.NameAr.Contains(term) || (p.NameEn != null && p.NameEn.Contains(term))
                                           || p.Code.StartsWith(codeStart) || p.Id == includeId);
        }

        var rows = await products
            .OrderByDescending(p => p.Id == includeId)
            .ThenBy(LocalizedNames.Selector<Products>(language))
            .Take(ProductLookupQuery.MaxItems)
            .Select(p => new ProductLookupDto(
                p.Id,
                p.Code,
                en ? p.NameEn ?? p.NameAr : p.NameAr,
                p.SellingPrice,
                p.PointsPerUnit,
                p.IsActive,
                warehouseId == null
                    ? null
                    : context.Stocks.Where(s => s.ProductId == p.Id && s.WarehouseId == warehouseId).Sum(s => (decimal?)s.Quantity) ?? 0))
            .ToListAsync(cancellationToken);

        // The held product comes first only so the limit never drops it; the list shows by name.
        IReadOnlyList<ProductLookupDto> list = rows.OrderBy(p => p.Name, StringComparer.CurrentCulture).ToList();
        return Result<IReadOnlyList<ProductLookupDto>>.Success(list, HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<LookupDto>>> ProductCategoriesAsync(int? includeId, CancellationToken cancellationToken = default)
    {
        var language = localization.CurrentLanguage;
        var rows = await context.ProductCategories
            .AsNoTracking()
            .Where(c => c.IsActive || c.Id == includeId)
            .OrderByName(language)
            .Select(c => new { c.Id, c.NameAr, c.NameEn })
            .ToListAsync(cancellationToken);

        IReadOnlyList<LookupDto> list = rows
            .Select(c => new LookupDto(c.Id, LocalizedNames.Pick(c.NameAr, c.NameEn, language)))
            .ToList();
        return Result<IReadOnlyList<LookupDto>>.Success(list, HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<WarehouseLookupDto>>> WarehousesAsync(
        WarehouseLookupPurpose purpose, int? includeId, CancellationToken cancellationToken = default)
    {
        var language = localization.CurrentLanguage;
        var userId = currentUser.UserId;
        var warehouses = context.Warehouses.AsNoTracking();
        if (purpose == WarehouseLookupPurpose.Movement)
            warehouses = warehouses.Where(w => w.Status == WarehouseStatus.Active || w.Id == includeId);

        var rows = await warehouses
            .OrderByDescending(w => w.IsDefault)
            .ThenBy(LocalizedNames.Selector<Warehouse>(language))
            .Select(w => new { w.Id, w.NameAr, w.NameEn, w.IsDefault, IsMine = userId != null && w.Keepers.Any(k => k.UserId == userId), w.Status })
            .ToListAsync(cancellationToken);

        IReadOnlyList<WarehouseLookupDto> list = rows
            .Select(w => new WarehouseLookupDto(w.Id, LocalizedNames.Pick(w.NameAr, w.NameEn, language), w.IsDefault, w.IsMine, w.Status.ToString()))
            .ToList();
        return Result<IReadOnlyList<WarehouseLookupDto>>.Success(list, HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<UserLookupDto>>> UsersAsync(UserLookupQuery query, CancellationToken cancellationToken = default)
    {
        var en = LocalizedNames.IsEnglish(localization.CurrentLanguage);
        var includeId = string.IsNullOrWhiteSpace(query.IncludeId) ? null : query.IncludeId.Trim();
        // Keeper is the only purpose so far.
        var users = context.Users.AsNoTracking().Where(u =>
            (!u.IsDeleted && u.Status == UserStatus.Active && u.UserType != UserType.Customer && u.UserType != UserType.Plumber)
            || u.Id == includeId);
        if (query.Search?.Trim() is { Length: > 0 } term)
            users = users.Where(u => u.FullName.Contains(term) || u.Id == includeId);

        var rows = await users
            .OrderByDescending(u => u.Id == includeId)
            .ThenBy(u => u.FullName)
            .Take(UserLookupQuery.MaxItems)
            .Select(u => new UserLookupDto(
                u.Id,
                u.FullName,
                u.PermissionCategory == null ? null : en ? u.PermissionCategory.NameEn ?? u.PermissionCategory.NameAr : u.PermissionCategory.NameAr))
            .ToListAsync(cancellationToken);

        IReadOnlyList<UserLookupDto> list = rows.OrderBy(u => u.Name, StringComparer.CurrentCulture).ToList();
        return Result<IReadOnlyList<UserLookupDto>>.Success(list, HttpStatusCode.OK);
    }
}
