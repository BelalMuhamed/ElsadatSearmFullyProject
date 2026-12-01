using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Infrastructure.Printing;

/// <summary>
/// Makes the company logo small enough to embed in every print and export (F12): the source file is
/// 1024 px / 1.5 MB, and an .xlsx embeds a picture as-is. Uses QuestPDF's own renderer, so no image
/// library is added and nothing depends on <c>System.Drawing</c> (Windows-only).
/// </summary>
public static class LogoImage
{
    /// <summary>Enough for the 56 pt A4 header logo at 300 dpi.</summary>
    public const int DefaultSizePx = 300;

    /// <summary>One point is one pixel at this resolution.</summary>
    private const int PixelsPerPointDpi = 72;

    /// <summary>
    /// Redraws <paramref name="image"/> centered on a transparent square of <paramref name="sizePx"/>
    /// pixels and returns it as PNG. Throws when the bytes are not an image QuestPDF can read.
    /// </summary>
    /// <param name="image">PNG or JPEG bytes.</param>
    /// <param name="sizePx">The side of the square, in pixels.</param>
    public static byte[] Shrink(byte[] image, int sizePx = DefaultSizePx)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sizePx);

        var document = Document.Create(container => container.Page(page =>
        {
            page.Size(sizePx, sizePx, Unit.Point);
            page.Margin(0);
            page.PageColor(Colors.Transparent);
            page.Content().AlignCenter().AlignMiddle().Image(image).FitArea();
        }));

        return document.GenerateImages(new ImageGenerationSettings
        {
            ImageFormat = ImageFormat.Png,
            RasterDpi = PixelsPerPointDpi
        }).Single();
    }
}
