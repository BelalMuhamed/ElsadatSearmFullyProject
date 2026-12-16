using Application.DTOs.Authorization;
using Application.DTOs.Inventory;
using Application.DTOs.Settings;
using Domain.Common;

namespace Application.Services.contract.Inventory;

/// <summary>Product categories, one level (contract M4 §1.2, §2.2).</summary>
public interface IProductCategoryService
{
    /// <summary>Every category, inactive ones too, by name, without paging.</summary>
    Task<Result<IReadOnlyList<ProductCategoryDto>>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>New category → 201. 409 <c>ProductCategory.NameTaken</c>.</summary>
    Task<Result<CreatedIdDto>> AddAsync(ReferenceNameRequest request, CancellationToken cancellationToken = default);

    /// <summary>Renames a category. 404 <c>ProductCategory.NotFound</c>, 409 <c>ProductCategory.NameTaken</c>.</summary>
    Task<Result<CreatedIdDto>> UpdateAsync(int id, ReferenceNameRequest request, CancellationToken cancellationToken = default);

    /// <summary>Hides or shows a category for new products; its products stay.</summary>
    Task<Result<CreatedIdDto>> SetActiveAsync(int id, bool isActive, CancellationToken cancellationToken = default);

    /// <summary>Deletes a category no product uses. 409 <c>ProductCategory.HasProducts</c> with the count.</summary>
    Task<Result<CreatedIdDto>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
