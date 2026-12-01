namespace Application.DTOs.Files;

/// <summary>An uploaded file as the module receives it (from <c>IFormFile</c> in the controller).</summary>
/// <param name="Content">The upload stream.</param>
/// <param name="FileName">The name the browser sent; it is cleaned before use.</param>
public sealed record AttachmentUpload(Stream Content, string? FileName);

/// <summary>A stored file as a screen shows it.</summary>
/// <param name="Id">The attachment id, used to download or delete it through its module.</param>
/// <param name="FileName">The cleaned name.</param>
/// <param name="ContentType">The MIME type found from the bytes.</param>
/// <param name="SizeBytes">The size in bytes.</param>
/// <param name="CreatedAt">When it was uploaded (UTC).</param>
public sealed record AttachmentDto(Guid Id, string FileName, string ContentType, long SizeBytes, DateTime CreatedAt);
