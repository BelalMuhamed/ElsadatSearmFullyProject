using Domain.Common;

namespace Domain.Entities.Files;

/// <summary>
/// One stored file (F11, D8): a product photo, an expense receipt, an inspection photo, the logo, a
/// message attachment. It belongs to one owner (type + id), which the owning module checks before
/// showing or deleting it. The bytes live in <c>IFileStorage</c> under <see cref="StorageKey"/>.
/// </summary>
public class Attachment : IAuditedEntity
{
    public const int OwnerTypeMaxLength = 40;
    public const int OwnerIdMaxLength = 64;
    public const int FileNameMaxLength = 255;
    public const int ContentTypeMaxLength = 100;
    public const int StorageKeyMaxLength = 200;

    public Guid Id { get; set; }

    /// <summary>What the file belongs to, a constant chosen by the owning module (e.g. <c>Product</c>).</summary>
    public string OwnerType { get; set; } = string.Empty;

    /// <summary>The owner's id, as text so any key type fits.</summary>
    public string OwnerId { get; set; } = string.Empty;

    /// <summary>The cleaned file name shown and used for download.</summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>The MIME type found from the file's bytes, never from the client.</summary>
    public string ContentType { get; set; } = string.Empty;

    /// <summary>The size in bytes.</summary>
    public long SizeBytes { get; set; }

    /// <summary>Where the bytes are in <c>IFileStorage</c>, e.g. <c>2026/12/3f2a….png</c>; no user text in it.</summary>
    public string StorageKey { get; set; } = string.Empty;

    /// <inheritdoc />
    public string? CreatedBy { get; set; }

    /// <inheritdoc />
    public DateTime CreatedAt { get; set; }

    /// <inheritdoc />
    public string? UpdatedBy { get; set; }

    /// <inheritdoc />
    public DateTime? UpdatedAt { get; set; }
}
