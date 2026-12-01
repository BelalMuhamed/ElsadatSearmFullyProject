using System.Globalization;
using System.Net;
using Application.Common;
using Application.DTOs.Files;
using Application.Services.contract.Files;
using Domain.Common;
using Domain.Entities.Files;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.FileServices;

/// <inheritdoc />
public sealed class AttachmentService(
    AppDbContext context,
    IFileStorage storage,
    TimeProvider clock) : IAttachmentService
{
    private const string EmptyKey = "File.Empty";
    private const string TooLargeKey = "File.TooLarge";
    private const string TypeNotAllowedKey = "File.TypeNotAllowed";
    private const string NotFoundKey = "File.NotFound";
    private const string KeyMonthFormat = "yyyy/MM";
    private const int CopyBufferSize = 81920;

    /// <inheritdoc />
    public async Task<Result<AttachmentDto>> AddAsync(string ownerType, string ownerId, AttachmentUpload upload, AllowedFileKinds allowed,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ownerType);
        ArgumentException.ThrowIfNullOrWhiteSpace(ownerId);
        ArgumentNullException.ThrowIfNull(upload);

        // Read at most one byte past the limit: the client's Content-Length is not trusted.
        using var buffer = new MemoryStream();
        await CopyAtMostAsync(upload.Content, buffer, FileRules.MaxSizeBytes + 1, cancellationToken);
        if (buffer.Length == 0)
            return Result<AttachmentDto>.FailureKey(EmptyKey);
        if (buffer.Length > FileRules.MaxSizeBytes)
            return Result<AttachmentDto>.FailureKey(TooLargeKey);

        var head = buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, FileRules.SignatureLength));
        var type = FileRules.Detect(head);
        if (type is null || (allowed & type.Kind) == 0)
            return Result<AttachmentDto>.FailureKey(TypeNotAllowedKey);

        var id = Guid.NewGuid();
        var month = clock.GetUtcNow().UtcDateTime.ToString(KeyMonthFormat, CultureInfo.InvariantCulture);
        var key = $"{month}/{id:N}{type.Extension}";

        buffer.Position = 0;
        await storage.SaveAsync(key, buffer, cancellationToken);

        var attachment = new Attachment
        {
            Id = id,
            OwnerType = ownerType,
            OwnerId = ownerId,
            FileName = FileRules.CleanFileName(upload.FileName, type),
            ContentType = type.ContentType,
            SizeBytes = buffer.Length,
            StorageKey = key
        };
        context.Attachments.Add(attachment);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // The row was not saved: don't leave its bytes behind.
            await storage.DeleteAsync(key, CancellationToken.None);
            throw;
        }

        return Result<AttachmentDto>.Success(
            new AttachmentDto(attachment.Id, attachment.FileName, attachment.ContentType, attachment.SizeBytes, attachment.CreatedAt),
            HttpStatusCode.Created);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AttachmentDto>> ListAsync(string ownerType, string ownerId, CancellationToken cancellationToken = default)
        => await Owned(ownerType, ownerId)
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new AttachmentDto(a.Id, a.FileName, a.ContentType, a.SizeBytes, a.CreatedAt))
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<Result<FileDownload>> OpenAsync(Guid id, string ownerType, string ownerId, CancellationToken cancellationToken = default)
    {
        var file = await Owned(ownerType, ownerId)
            .Where(a => a.Id == id)
            .Select(a => new { a.FileName, a.ContentType, a.StorageKey })
            .FirstOrDefaultAsync(cancellationToken);
        if (file is null)
            return Result<FileDownload>.FailureKey(NotFoundKey, HttpStatusCode.NotFound);

        await using var stream = await storage.OpenReadAsync(file.StorageKey, cancellationToken)
            ?? throw new InvalidOperationException($"Attachment {id} has a row but no stored file.");

        using var content = new MemoryStream();
        await stream.CopyToAsync(content, cancellationToken);
        return Result<FileDownload>.Success(new FileDownload(content.ToArray(), file.FileName, file.ContentType));
    }

    /// <inheritdoc />
    public async Task<Result<bool>> DeleteAsync(Guid id, string ownerType, string ownerId, CancellationToken cancellationToken = default)
    {
        var attachment = await Owned(ownerType, ownerId).FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        if (attachment is null)
            return Result<bool>.FailureKey(NotFoundKey, HttpStatusCode.NotFound);

        context.Attachments.Remove(attachment);
        await context.SaveChangesAsync(cancellationToken);
        await storage.DeleteAsync(attachment.StorageKey, cancellationToken);
        return Result<bool>.Success(true);
    }

    private IQueryable<Attachment> Owned(string ownerType, string ownerId)
        => context.Attachments.Where(a => a.OwnerType == ownerType && a.OwnerId == ownerId);

    private static async Task CopyAtMostAsync(Stream source, Stream destination, long limit, CancellationToken cancellationToken)
    {
        var chunk = new byte[CopyBufferSize];
        long total = 0;
        while (total < limit)
        {
            var read = await source.ReadAsync(chunk.AsMemory(0, (int)Math.Min(chunk.Length, limit - total)), cancellationToken);
            if (read == 0)
                break;
            await destination.WriteAsync(chunk.AsMemory(0, read), cancellationToken);
            total += read;
        }
    }
}
