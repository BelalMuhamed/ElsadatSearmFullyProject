using Application.Common;
using Application.DTOs.Files;
using Domain.Common;

namespace Application.Services.contract.Files;

/// <summary>
/// Stores and reads files that belong to a record (F11, D8). There is no public endpoint: each module
/// checks its own permission on the owner, then calls this service with the owner type and id. Every
/// call is scoped to that owner, so a file id from another record is «not found».
/// </summary>
public interface IAttachmentService
{
    /// <summary>
    /// Checks and stores an upload: 400 <c>File.Empty</c>, <c>File.TooLarge</c> (over
    /// <see cref="FileRules.MaxSizeBytes"/>) or <c>File.TypeNotAllowed</c> (bytes are not one of
    /// <paramref name="allowed"/>). Saves the row at once; the uploader comes from the token.
    /// </summary>
    /// <param name="ownerType">The owning module's constant, e.g. <c>Product</c>.</param>
    /// <param name="ownerId">The owner's id.</param>
    /// <param name="upload">The stream and the browser's file name.</param>
    /// <param name="allowed">The kinds this owner accepts.</param>
    /// <param name="cancellationToken">Cancels the read, write and save.</param>
    Task<Result<AttachmentDto>> AddAsync(string ownerType, string ownerId, AttachmentUpload upload, AllowedFileKinds allowed,
        CancellationToken cancellationToken = default);

    /// <summary>The owner's files, newest first.</summary>
    /// <param name="ownerType">The owning module's constant.</param>
    /// <param name="ownerId">The owner's id.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    Task<IReadOnlyList<AttachmentDto>> ListAsync(string ownerType, string ownerId, CancellationToken cancellationToken = default);

    /// <summary>The file for download, or 404 <c>File.NotFound</c> when it is not the owner's.</summary>
    /// <param name="id">The attachment id.</param>
    /// <param name="ownerType">The owning module's constant.</param>
    /// <param name="ownerId">The owner's id.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    Task<Result<FileDownload>> OpenAsync(Guid id, string ownerType, string ownerId, CancellationToken cancellationToken = default);

    /// <summary>Deletes the row and the bytes, or 404 <c>File.NotFound</c> when it is not the owner's.</summary>
    /// <param name="id">The attachment id.</param>
    /// <param name="ownerType">The owning module's constant.</param>
    /// <param name="ownerId">The owner's id.</param>
    /// <param name="cancellationToken">Cancels the delete.</param>
    Task<Result<bool>> DeleteAsync(Guid id, string ownerType, string ownerId, CancellationToken cancellationToken = default);
}
