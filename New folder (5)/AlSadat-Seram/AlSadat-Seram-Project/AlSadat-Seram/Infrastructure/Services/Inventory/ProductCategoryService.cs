using Application.Common;
using Application.DTOs.Authorization;
using Application.DTOs.Inventory;
using Application.DTOs.Settings;
using Application.Services.contract.Inventory;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Infrastructure.Services.Inventory;

/// <inheritdoc cref="IProductCategoryService" />
public sealed class ProductCategoryService(AppDbContext context, ILocalizationService localization) : IProductCategoryService
{
    private const string NotFound = "ProductCategory.NotFound";
    private const string NameTaken = "ProductCategory.NameTaken";
    private const string HasProducts = "ProductCategory.HasProducts";
    private const string Saved = "ProductCategory.Saved";

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<ProductCategoryDto>>> ListAsync(CancellationToken cancellationToken = default)
    {
        var language = localization.CurrentLanguage;
        var rows = await context.ProductCategories
            .AsNoTracking()
            .OrderByName(language)
            .Select(c => new
            {
                c.Id,
                c.NameAr,
                c.NameEn,
                c.IsActive,
                ProductCount = context.Products.Count(p => p.CategoryId == c.Id)
            })
            .ToListAsync(cancellationToken);

        IReadOnlyList<ProductCategoryDto> list = rows
            .Select(c => new ProductCategoryDto(c.Id, LocalizedNames.Pick(c.NameAr, c.NameEn, language), c.NameAr, c.NameEn,
                c.IsActive, c.ProductCount))
            .ToList();
        return Result<IReadOnlyList<ProductCategoryDto>>.Success(list, HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> AddAsync(ReferenceNameRequest request, CancellationToken cancellationToken = default)
    {
        if (await NameExistsAsync(request, exceptId: null, cancellationToken))
            return Result<CreatedIdDto>.FailureKey(NameTaken, HttpStatusCode.Conflict);

        var category = new ProductCategory();
        LocalizedNames.Apply(category, request.NameAr, request.NameEn);
        context.ProductCategories.Add(category);
        await context.SaveChangesAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey(Saved, new CreatedIdDto(category.Id), HttpStatusCode.Created);
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> UpdateAsync(int id, ReferenceNameRequest request, CancellationToken cancellationToken = default)
    {
        var category = await context.ProductCategories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
            return Result<CreatedIdDto>.FailureKey(NotFound, HttpStatusCode.NotFound);
        if (await NameExistsAsync(request, exceptId: id, cancellationToken))
            return Result<CreatedIdDto>.FailureKey(NameTaken, HttpStatusCode.Conflict);

        LocalizedNames.Apply(category, request.NameAr, request.NameEn);
        await context.SaveChangesAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey(Saved, new CreatedIdDto(id));
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> SetActiveAsync(int id, bool isActive, CancellationToken cancellationToken = default)
    {
        var category = await context.ProductCategories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
            return Result<CreatedIdDto>.FailureKey(NotFound, HttpStatusCode.NotFound);

        category.IsActive = isActive;
        await context.SaveChangesAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey(isActive ? "ProductCategory.Activated" : "ProductCategory.Deactivated", new CreatedIdDto(id));
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await context.ProductCategories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
            return Result<CreatedIdDto>.FailureKey(NotFound, HttpStatusCode.NotFound);

        var products = await context.Products.CountAsync(p => p.CategoryId == id, cancellationToken);
        if (products > 0)
            return Result<CreatedIdDto>.FailureKey(HasProducts, HttpStatusCode.Conflict, products);

        context.ProductCategories.Remove(category);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (SqlErrors.IsForeignKeyViolation(exception))
        {
            // A product was added to it meanwhile.
            var now = await context.Products.CountAsync(p => p.CategoryId == id, cancellationToken);
            return Result<CreatedIdDto>.FailureKey(HasProducts, HttpStatusCode.Conflict, now);
        }
        return Result<CreatedIdDto>.SuccessKey("ProductCategory.Deleted", new CreatedIdDto(id));
    }

    private Task<bool> NameExistsAsync(ReferenceNameRequest request, int? exceptId, CancellationToken cancellationToken)
    {
        var name = request.NameAr.Trim();
        return context.ProductCategories.AnyAsync(c => c.NameAr == name && c.Id != exceptId, cancellationToken);
    }
}
