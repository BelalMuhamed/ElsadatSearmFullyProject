using Application.CommonPagination;
using Application.DTOs.Authorization;
using Application.DTOs.Files;
using Application.DTOs.Inventory;
using Domain.Common;

namespace Application.Services.contract.Inventory;

/// <summary>Products, screens 31 and 32 (contract M4 §1.3, §2.1).</summary>
public interface IProductService
{
    /// <summary>One page of products by name, with the total quantity in all warehouses.</summary>
    Task<Result<PagedResult<ProductListItemDto>>> ListAsync(ProductListQuery query, CancellationToken cancellationToken = default);

    /// <summary>The product file head and its warehouse cards; costs null without <c>Inventory.Stock.ViewCost</c>.</summary>
    Task<Result<ProductDetailsDto>> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// New product → 201. 400 <c>Product.InvalidCode</c>; 409 <c>Product.CodeTaken</c> / <c>Product.NameTaken</c>;
    /// 404 <c>ProductCategory.NotFound</c>; 409 <c>ProductCategory.Inactive</c>.
    /// </summary>
    Task<Result<CreatedIdDto>> AddAsync(SaveProductRequest request, CancellationToken cancellationToken = default);

    /// <summary>Edits a product; 409 <c>Product.CodeLocked</c> when the code changes after the product moved.</summary>
    Task<Result<CreatedIdDto>> UpdateAsync(int id, SaveProductRequest request, CancellationToken cancellationToken = default);

    /// <summary>Takes a product out of new documents, or puts it back; allowed with stock (contract M4 §1.3).</summary>
    Task<Result<CreatedIdDto>> SetActiveAsync(int id, bool isActive, CancellationToken cancellationToken = default);

    /// <summary>The product's image; 404 <c>Product.NoImage</c>.</summary>
    Task<Result<FileDownload>> GetImageAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces the product's image (one per product). 400 <c>Product.ImageTooLarge</c> over
    /// <c>Products.MaxImageBytes</c>, <c>File.Empty</c> or <c>File.TypeNotAllowed</c>.
    /// </summary>
    /// <param name="id">The product.</param>
    /// <param name="upload">The picture.</param>
    /// <param name="sizeBytes">The upload's length, checked before it is read.</param>
    /// <param name="cancellationToken">Cancels the upload.</param>
    Task<Result<CreatedIdDto>> SetImageAsync(int id, AttachmentUpload upload, long sizeBytes, CancellationToken cancellationToken = default);

    /// <summary>Removes the product's image.</summary>
    Task<Result<CreatedIdDto>> RemoveImageAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>The products as Excel or PDF (D59); 400 <c>Export.UnknownColumn</c> / <c>Export.TooManyRows</c>.</summary>
    Task<Result<FileDownload>> ExportAsync(ProductExportQuery query, CancellationToken cancellationToken = default);
}
