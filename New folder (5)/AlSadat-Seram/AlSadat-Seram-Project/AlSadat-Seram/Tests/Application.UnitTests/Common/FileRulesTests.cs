using Application.Common;
using Xunit;

namespace Application.UnitTests.Common;

/// <summary>Unit tests for <see cref="FileRules"/> (F11) — pure, no disk.</summary>
public class FileRulesTests
{
    private static readonly byte[] PngHead = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0x0D];
    private static readonly byte[] JpegHead = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, 0x4A, 0x46, 0x49, 0x46, 0, 1];
    private static readonly byte[] WebpHead = [.. "RIFF"u8, 0x24, 0, 0, 0, .. "WEBP"u8];
    private static readonly byte[] PdfHead = [.. "%PDF-1.7\n%"u8, 0xE2, 0xE3];

    [Fact]
    public void Png_is_an_image() => Assert.Equal("image/png", FileRules.Detect(PngHead)!.ContentType);

    [Fact]
    public void Jpeg_is_an_image() => Assert.Equal(".jpg", FileRules.Detect(JpegHead)!.Extension);

    [Fact]
    public void Webp_is_an_image() => Assert.Equal(AllowedFileKinds.Image, FileRules.Detect(WebpHead)!.Kind);

    [Fact]
    public void Pdf_is_a_pdf() => Assert.Equal(AllowedFileKinds.Pdf, FileRules.Detect(PdfHead)!.Kind);

    [Fact]
    public void Riff_that_is_not_webp_is_refused() // e.g. a WAV or AVI renamed to .webp
        => Assert.Null(FileRules.Detect([.. "RIFF"u8, 0x24, 0, 0, 0, .. "WAVE"u8]));

    [Fact]
    public void Html_renamed_to_png_is_refused()
        => Assert.Null(FileRules.Detect("<html><script>"u8));

    [Fact]
    public void Exe_is_refused() => Assert.Null(FileRules.Detect([0x4D, 0x5A, 0x90, 0, 3, 0, 0, 0, 4, 0, 0, 0]));

    [Fact]
    public void Empty_file_is_refused() => Assert.Null(FileRules.Detect([]));

    [Theory]
    [InlineData("إيصال مصروف.png", "إيصال مصروف.png")]
    [InlineData(@"C:\Users\x\Desktop\receipt.PNG", "receipt.png")]
    [InlineData("../../etc/passwd", "passwd.png")]
    [InlineData("photo.exe", "photo.png")] // the detected type decides the extension
    [InlineData("a<b>c:d|e?.png", "abcde.png")]
    [InlineData("", "file.png")]
    [InlineData(null, "file.png")]
    [InlineData("....png", "file.png")]
    public void File_name_is_cleaned(string? clientName, string expected)
        => Assert.Equal(expected, FileRules.CleanFileName(clientName, FileRules.Detect(PngHead)!));

    [Fact]
    public void Long_file_name_is_cut_but_keeps_its_extension()
    {
        var name = FileRules.CleanFileName(new string('x', 400) + ".pdf", FileRules.Detect(PdfHead)!);
        Assert.Equal(FileRules.MaxFileNameLength, name.Length);
        Assert.EndsWith(".pdf", name);
    }
}
