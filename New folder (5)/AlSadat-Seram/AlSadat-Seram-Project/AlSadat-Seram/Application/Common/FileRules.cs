namespace Application.Common;

/// <summary>The kinds of file an upload may carry (F11). A module allows one or both.</summary>
[Flags]
public enum AllowedFileKinds
{
    /// <summary>PNG, JPEG or WEBP picture (product photo, receipt, inspection photo, logo).</summary>
    Image = 1,

    /// <summary>PDF document (message attachment, scanned receipt).</summary>
    Pdf = 2
}

/// <summary>A file type recognised from its first bytes.</summary>
/// <param name="Kind">Image or PDF.</param>
/// <param name="ContentType">The MIME type stored and sent back.</param>
/// <param name="Extension">The extension the stored name gets, with the dot.</param>
public sealed record DetectedFileType(AllowedFileKinds Kind, string ContentType, string Extension);

/// <summary>
/// Upload rules (F11): the type comes from the file's first bytes, never from its extension or the
/// client's content type; the size is capped; the name is cleaned before it is stored or sent back.
/// </summary>
public static class FileRules
{
    /// <summary>The largest file accepted: 10 MB.</summary>
    public const long MaxSizeBytes = 10 * 1024 * 1024;

    /// <summary>The longest stored file name, extension included.</summary>
    public const int MaxFileNameLength = 255;

    /// <summary>The name used when nothing usable is left after cleaning.</summary>
    public const string FallbackName = "file";

    /// <summary>How many leading bytes <see cref="Detect"/> needs.</summary>
    public const int SignatureLength = 12;

    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] Riff = "RIFF"u8.ToArray();
    private static readonly byte[] Webp = "WEBP"u8.ToArray();
    private static readonly byte[] Pdf = "%PDF-"u8.ToArray();
    private const int WebpTagOffset = 8;

    private static readonly DetectedFileType PngType = new(AllowedFileKinds.Image, "image/png", ".png");
    private static readonly DetectedFileType JpegType = new(AllowedFileKinds.Image, "image/jpeg", ".jpg");
    private static readonly DetectedFileType WebpType = new(AllowedFileKinds.Image, "image/webp", ".webp");
    private static readonly DetectedFileType PdfType = new(AllowedFileKinds.Pdf, "application/pdf", ".pdf");

    /// <summary>Recognises PNG, JPEG, WEBP and PDF from the first bytes; null for anything else.</summary>
    /// <param name="head">The file's first bytes (at least <see cref="SignatureLength"/> when the file is that long).</param>
    public static DetectedFileType? Detect(ReadOnlySpan<byte> head)
    {
        if (head.StartsWith(Png))
            return PngType;
        if (head.StartsWith(Jpeg))
            return JpegType;
        if (head.StartsWith(Riff) && head.Length >= WebpTagOffset + Webp.Length && head.Slice(WebpTagOffset, Webp.Length).SequenceEqual(Webp))
            return WebpType;
        if (head.StartsWith(Pdf))
            return PdfType;
        return null;
    }

    /// <summary>
    /// A safe name to store and send back: no folders, no control or path characters, at most
    /// <see cref="MaxFileNameLength"/> characters, ending with the detected type's extension.
    /// </summary>
    /// <param name="clientName">The name the browser sent (may hold a path or nothing).</param>
    /// <param name="type">The type found by <see cref="Detect"/>.</param>
    public static string CleanFileName(string? clientName, DetectedFileType type)
    {
        var name = clientName ?? string.Empty;
        var lastSeparator = name.LastIndexOfAny(['/', '\\']);
        if (lastSeparator >= 0)
            name = name[(lastSeparator + 1)..];

        var invalid = Path.GetInvalidFileNameChars();
        var kept = new string(name.Where(c => !char.IsControl(c) && Array.IndexOf(invalid, c) < 0 && c is not ('<' or '>' or ':' or '"' or '|' or '?' or '*')).ToArray());
        var stem = Path.GetFileNameWithoutExtension(kept).Trim().TrimEnd('.');
        if (stem.Length == 0)
            stem = FallbackName;

        var maxStem = MaxFileNameLength - type.Extension.Length;
        if (stem.Length > maxStem)
            stem = stem[..maxStem];

        return stem + type.Extension;
    }
}
