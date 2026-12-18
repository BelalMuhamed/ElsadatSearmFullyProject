using Application.Common;
using Application.CommonPagination;
using Application.DTOs.Authorization;
using Application.DTOs.Export;
using Application.DTOs.Files;
using Application.DTOs.Inventory;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Export;
using Application.Services.contract.Files;
using Application.Services.contract.Inventory;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Domain.Entities;
using Infrastructure.Data;
using Infrastructure.Printing;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Infrastructure.Services.Inventory;

/// <inheritdoc cref="IProductService" />
public sealed class ProductService(
    AppDbContext context,
    IAttachmentService attachments,
    IExportService export,
    ICurrentUserService currentUser,
    ILocalizationService localization) : IProductService
{
    private const string NotFound = "Product.NotFound";
    private const string CodeTaken = "Product.CodeTaken";
    private const string NameTaken = "Product.NameTaken";
    private const string InvalidCode = "Product.InvalidCode";
    private const string CodeLocked = "Product.CodeLocked";
    private const string NoImage = "Product.NoImage";
    private const string Saved = "Product.Saved";

    /// <inheritdoc />
    public async Task<Result<PagedResult<ProductListItemDto>>> ListAsync(ProductListQuery query, CancellationToken cancellationToken = default)
    {
        var page = await Rows(Filtered(query.Search, query.CategoryId, query.IsActive))
            .ToPagedResultAsync(query, cancellationToken);
        return Result<PagedResult<ProductListItemDto>>.Success(page, HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<ProductDetailsDto>> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var en = LocalizedNames.IsEnglish(localization.CurrentLanguage);
        var ownerId = id.ToString();
        var product = await context.Products
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new
            {
                p.Id,
                p.Code,
                p.NameAr,
                p.NameEn,
                p.CategoryId,
                CategoryName = en ? p.Category.NameEn ?? p.Category.NameAr : p.Category.NameAr,
                p.SellingPrice,
                p.PointsPerUnit,
                p.MinStockPerWarehouse,
                p.IsActive,
                HasImage = context.Attachments.Any(a => a.OwnerType == Products.AttachmentOwner && a.OwnerId == ownerId),
                Moved = context.Stocks.Any(s => s.ProductId == p.Id) || p.PurchaseInvoiceItems.Any() || p.SalesInvoiceItems.Any()
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (product is null)
            return Result<ProductDetailsDto>.FailureKey(NotFound, HttpStatusCode.NotFound);

        var stocks = await context.Stocks
            .AsNoTracking()
            .Where(s => s.ProductId == id)
            .OrderByDescending(s => s.Warehouse.IsDefault)
            .ThenBy(s => en ? s.Warehouse.NameEn ?? s.Warehouse.NameAr : s.Warehouse.NameAr)
            .Select(s => new
            {
                s.WarehouseId,
                Name = en ? s.Warehouse.NameEn ?? s.Warehouse.NameAr : s.Warehouse.NameAr,
                s.Quantity,
                s.AvgCost
            })
            .ToListAsync(cancellationToken);

        // «نفد من …»: when an empty warehouse's balance last hit zero.
        var emptyWarehouseIds = stocks.Where(s => s.Quantity <= 0).Select(s => s.WarehouseId).ToList();
        var outSince = emptyWarehouseIds.Count == 0
            ? []
            : await context.StockMovements
                .AsNoTracking()
                .Where(m => m.ProductId == id && emptyWarehouseIds.Contains(m.WarehouseId) && m.BalanceAfter <= 0)
                .GroupBy(m => m.WarehouseId)
                .Select(g => new { WarehouseId = g.Key, At = g.Max(m => m.OccurredAt) })
                .ToDictionaryAsync(o => o.WarehouseId, o => DateOnly.FromDateTime(CompanyClock.ToLocal(o.At)), cancellationToken);

        var showCost = currentUser.HasPermission(InventoryPermissions.StockViewCost);
        var warehouses = stocks
            .Select(s => new ProductWarehouseDto(
                s.WarehouseId,
                s.Name,
                s.Quantity,
                StockLevels.Of(s.Quantity, product.MinStockPerWarehouse).ToString(),
                showCost ? s.AvgCost : null,
                showCost ? s.Quantity * s.AvgCost : null,
                outSince.TryGetValue(s.WarehouseId, out var since) ? since : null))
            .ToList();

        return Result<ProductDetailsDto>.Success(new ProductDetailsDto(
            product.Id,
            product.Code,
            LocalizedNames.Pick(product.NameAr, product.NameEn, localization.CurrentLanguage),
            product.NameAr,
            product.NameEn,
            product.CategoryId,
            product.CategoryName,
            product.SellingPrice,
            product.PointsPerUnit,
            product.MinStockPerWarehouse,
            product.IsActive,
            product.HasImage,
            product.Moved,
            warehouses), HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> AddAsync(SaveProductRequest request, CancellationToken cancellationToken = default)
    {
        var checkedRequest = await CheckAsync(request, existing: null, cancellationToken);
        if (checkedRequest.Failure is { } failure)
            return failure;

        var product = new Products();
        Apply(product, request, checkedRequest.Code);
        context.Products.Add(product);
        await context.SaveChangesAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey(Saved, new CreatedIdDto(product.Id), HttpStatusCode.Created);
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> UpdateAsync(int id, SaveProductRequest request, CancellationToken cancellationToken = default)
    {
        var product = await context.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product is null)
            return Result<CreatedIdDto>.FailureKey(NotFound, HttpStatusCode.NotFound);

        var checkedRequest = await CheckAsync(request, product, cancellationToken);
        if (checkedRequest.Failure is { } failure)
            return failure;
        if (checkedRequest.Code != product.Code && await HasMovedAsync(id, cancellationToken))
            return Result<CreatedIdDto>.FailureKey(CodeLocked, HttpStatusCode.Conflict);

        Apply(product, request, checkedRequest.Code);
        await context.SaveChangesAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey(Saved, new CreatedIdDto(id));
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> SetActiveAsync(int id, bool isActive, CancellationToken cancellationToken = default)
    {
        var product = await context.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product is null)
            return Result<CreatedIdDto>.FailureKey(NotFound, HttpStatusCode.NotFound);

        product.IsActive = isActive;
        await context.SaveChangesAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey(isActive ? "Product.Activated" : "Product.Deactivated", new CreatedIdDto(id));
    }

    /// <inheritdoc />
    public async Task<Result<FileDownload>> GetImageAsync(int id, CancellationToken cancellationToken = default)
    {
        var image = await CurrentImageAsync(id, cancellationToken);
        return image is null
            ? Result<FileDownload>.FailureKey(NoImage, HttpStatusCode.NotFound)
            : await attachments.OpenAsync(image.Id, Products.AttachmentOwner, id.ToString(), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> SetImageAsync(int id, AttachmentUpload upload, long sizeBytes, CancellationToken cancellationToken = default)
    {
        if (!await context.Products.AnyAsync(p => p.Id == id, cancellationToken))
            return Result<CreatedIdDto>.FailureKey(NotFound, HttpStatusCode.NotFound);
        if (sizeBytes > Products.MaxImageBytes)
            return Result<CreatedIdDto>.FailureKey("Product.ImageTooLarge", HttpStatusCode.BadRequest);

        var ownerId = id.ToString();
        var older = await attachments.ListAsync(Products.AttachmentOwner, ownerId, cancellationToken);
        var added = await attachments.AddAsync(Products.AttachmentOwner, ownerId, upload, AllowedFileKinds.Image, cancellationToken);
        if (!added.IsSuccess)
            return Result<CreatedIdDto>.FailureKey(added.MessageKey!, added.StatusCode);

        // One image per product: the new one replaces the old ones. Added first, so a failed upload keeps
        // the old image; a failed delete leaves an older extra that is never shown (the newest is read).
        foreach (var old in older)
            await attachments.DeleteAsync(old.Id, Products.AttachmentOwner, ownerId, cancellationToken);
        return Result<CreatedIdDto>.SuccessKey("Product.ImageSaved", new CreatedIdDto(id));
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> RemoveImageAsync(int id, CancellationToken cancellationToken = default)
    {
        if (!await context.Products.AnyAsync(p => p.Id == id, cancellationToken))
            return Result<CreatedIdDto>.FailureKey(NotFound, HttpStatusCode.NotFound);

        var ownerId = id.ToString();
        foreach (var image in await attachments.ListAsync(Products.AttachmentOwner, ownerId, cancellationToken))
            await attachments.DeleteAsync(image.Id, Products.AttachmentOwner, ownerId, cancellationToken);
        return Result<CreatedIdDto>.SuccessKey("Product.ImageRemoved", new CreatedIdDto(id));
    }

    /// <inheritdoc />
    public async Task<Result<FileDownload>> ExportAsync(ProductExportQuery query, CancellationToken cancellationToken = default)
    {
        var keys = (query.Columns ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (keys.Count == 0)
            keys = [.. ProductExportColumns.All];
        if (keys.FirstOrDefault(k => !ProductExportColumns.All.Contains(k)) is { } unknown)
            return Result<FileDownload>.FailureKey("Export.UnknownColumn", HttpStatusCode.BadRequest, unknown);

        var products = Filtered(query.Search, query.CategoryId, query.IsActive);
        var ids = (query.Ids ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(text => int.TryParse(text, out var value) ? value : (int?)null)
            .OfType<int>()
            .ToList();
        if (ids.Count > 0)
            products = products.Where(p => ids.Contains(p.Id));

        var en = LocalizedNames.IsEnglish(localization.CurrentLanguage);
        var rowsQuery = products
            .OrderBy(LocalizedNames.Selector<Products>(localization.CurrentLanguage))
            .Select(p => new
            {
                p.Code,
                Name = en ? p.NameEn ?? p.NameAr : p.NameAr,
                p.NameEn,
                Category = en ? p.Category.NameEn ?? p.Category.NameAr : p.Category.NameAr,
                p.SellingPrice,
                p.PointsPerUnit,
                p.MinStockPerWarehouse,
                TotalQuantity = context.Stocks.Where(s => s.ProductId == p.Id).Sum(s => (decimal?)s.Quantity) ?? 0,
                p.IsActive
            });
        if (ids.Count == 0 && query.Page is { } pageNumber && query.PageSize is { } size)
        {
            var paging = new PageRequest { Page = pageNumber, PageSize = size };
            rowsQuery = rowsQuery.Skip((paging.Page - 1) * paging.PageSize).Take(paging.PageSize);
        }
        // One row past the limit is enough for the export service to refuse (D45).
        var rows = await rowsQuery.Take(ExportLimits.MaxRows + 1).ToListAsync(cancellationToken);

        var active = localization.Resolve("Product.Status.Active");
        var inactive = localization.Resolve("Product.Status.Inactive");
        var table = new ExportTable(
            localization.Resolve("Products.Title"),
            "products",
            keys.Select(Column).ToList(),
            rows.Select(row => (IReadOnlyList<object?>)keys.Select(key => (object?)(key switch
            {
                ProductExportColumns.Code => row.Code,
                ProductExportColumns.Name => row.Name,
                ProductExportColumns.NameEn => row.NameEn,
                ProductExportColumns.Category => row.Category,
                ProductExportColumns.SellingPrice => row.SellingPrice,
                ProductExportColumns.PointsPerUnit => row.PointsPerUnit,
                ProductExportColumns.MinStockPerWarehouse => row.MinStockPerWarehouse,
                ProductExportColumns.TotalQuantity => row.TotalQuantity,
                ProductExportColumns.IsActive => row.IsActive ? active : inactive,
                _ => throw new ArgumentOutOfRangeException(nameof(query), key, "Unknown export column.")
            })).ToList()).ToList(),
            await ExportFiltersAsync(query, cancellationToken));
        return await export.ExportAsync(table, query.Format, cancellationToken);
    }

    /// <summary>The list's filters, shared with the export.</summary>
    private IQueryable<Products> Filtered(string? search, int? categoryId, bool? isActive)
    {
        var products = context.Products.AsNoTracking();
        if (search?.Trim() is { Length: > 0 } term)
        {
            var codeStart = ProductCodes.Normalize(term);
            products = products.Where(p => p.NameAr.Contains(term) || (p.NameEn != null && p.NameEn.Contains(term))
                                           || p.Code.StartsWith(codeStart));
        }
        if (categoryId is { } category)
            products = products.Where(p => p.CategoryId == category);
        if (isActive is { } active)
            products = products.Where(p => p.IsActive == active);
        return products;
    }

    /// <summary>The list rows, by the shown name, projected in SQL.</summary>
    private IQueryable<ProductListItemDto> Rows(IQueryable<Products> products)
    {
        var en = LocalizedNames.IsEnglish(localization.CurrentLanguage);
        return products
            .OrderBy(LocalizedNames.Selector<Products>(localization.CurrentLanguage))
            .ThenBy(p => p.Id)
            .Select(p => new ProductListItemDto(
                p.Id,
                p.Code,
                en ? p.NameEn ?? p.NameAr : p.NameAr,
                en ? p.Category.NameEn ?? p.Category.NameAr : p.Category.NameAr,
                p.SellingPrice,
                p.PointsPerUnit,
                context.Stocks.Where(s => s.ProductId == p.Id).Sum(s => (decimal?)s.Quantity) ?? 0,
                p.IsActive,
                context.Attachments.Any(a => a.OwnerType == Products.AttachmentOwner && a.OwnerId == p.Id.ToString())));
    }

    /// <summary>Validates the code, the names and the category; returns the stored code or the failure.</summary>
    private async Task<(string Code, Result<CreatedIdDto>? Failure)> CheckAsync(
        SaveProductRequest request, Products? existing, CancellationToken cancellationToken)
    {
        if (!ProductCodes.IsValid(request.Code))
            return (string.Empty, Result<CreatedIdDto>.FailureKey(InvalidCode, HttpStatusCode.BadRequest));

        var code = ProductCodes.Normalize(request.Code);
        var name = request.NameAr.Trim();
        var exceptId = existing?.Id;
        if (await context.Products.AnyAsync(p => p.Code == code && p.Id != exceptId, cancellationToken))
            return (code, Result<CreatedIdDto>.FailureKey(CodeTaken, HttpStatusCode.Conflict));
        if (await context.Products.AnyAsync(p => p.NameAr == name && p.Id != exceptId, cancellationToken))
            return (code, Result<CreatedIdDto>.FailureKey(NameTaken, HttpStatusCode.Conflict));

        var categoryId = request.CategoryId!.Value;
        var category = await context.ProductCategories
            .Where(c => c.Id == categoryId)
            .Select(c => new { c.IsActive })
            .FirstOrDefaultAsync(cancellationToken);
        if (category is null)
            return (code, Result<CreatedIdDto>.FailureKey("ProductCategory.NotFound", HttpStatusCode.NotFound));
        // A product may stay in a category that was deactivated after it was put there.
        if (!category.IsActive && existing?.CategoryId != categoryId)
            return (code, Result<CreatedIdDto>.FailureKey("ProductCategory.Inactive", HttpStatusCode.Conflict));

        return (code, null);
    }

    private static void Apply(Products product, SaveProductRequest request, string code)
    {
        LocalizedNames.Apply(product, request.NameAr, request.NameEn);
        product.Code = code;
        product.CategoryId = request.CategoryId!.Value;
        product.SellingPrice = request.SellingPrice!.Value;
        product.PointsPerUnit = request.PointsPerUnit!.Value;
        product.MinStockPerWarehouse = request.MinStockPerWarehouse;
    }

    /// <summary>
    /// True once the product has a stock movement or is on an invoice, even a draft (D133): its code
    /// is printed somewhere.
    /// </summary>
    private Task<bool> HasMovedAsync(int id, CancellationToken cancellationToken)
        => context.Products.AnyAsync(p => p.Id == id
            && (context.StockMovements.Any(m => m.ProductId == id) || p.PurchaseInvoiceItems.Any() || p.SalesInvoiceItems.Any()), cancellationToken);

    /// <summary>The newest image (the list is newest first), or null.</summary>
    private async Task<AttachmentDto?> CurrentImageAsync(int id, CancellationToken cancellationToken)
        => (await attachments.ListAsync(Products.AttachmentOwner, id.ToString(), cancellationToken)).FirstOrDefault();

    private ExportColumn Column(string key) => new(
        localization.Resolve($"Products.Column.{key}"),
        key switch
        {
            ProductExportColumns.SellingPrice => ExportColumnKind.Money,
            ProductExportColumns.PointsPerUnit => ExportColumnKind.Integer,
            ProductExportColumns.MinStockPerWarehouse or ProductExportColumns.TotalQuantity => ExportColumnKind.Quantity,
            _ => ExportColumnKind.Text
        });

    /// <summary>The filters printed above the table.</summary>
    private async Task<IReadOnlyList<ExportFilter>> ExportFiltersAsync(ProductExportQuery query, CancellationToken cancellationToken)
    {
        var list = new List<ExportFilter>();
        if (query.Search?.Trim() is { Length: > 0 } search)
            list.Add(new ExportFilter(localization.Resolve("Products.Filter.Search"), search));
        if (query.CategoryId is { } categoryId)
        {
            var name = await context.ProductCategories
                .Where(c => c.Id == categoryId)
                .Select(c => new { c.NameAr, c.NameEn })
                .FirstOrDefaultAsync(cancellationToken);
            if (name is not null)
                list.Add(new ExportFilter(localization.Resolve($"Products.Column.{ProductExportColumns.Category}"),
                    LocalizedNames.Pick(name.NameAr, name.NameEn, localization.CurrentLanguage)));
        }
        if (query.IsActive is { } isActive)
            list.Add(new ExportFilter(localization.Resolve($"Products.Column.{ProductExportColumns.IsActive}"),
                localization.Resolve(isActive ? "Product.Status.Active" : "Product.Status.Inactive")));
        return list;
    }
}
