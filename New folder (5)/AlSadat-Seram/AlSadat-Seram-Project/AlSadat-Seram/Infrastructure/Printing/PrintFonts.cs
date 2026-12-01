using QuestPDF.Drawing;

namespace Infrastructure.Printing;

/// <summary>
/// The print font (F12): IBM Plex Sans Arabic, the same family as the screens, embedded in this
/// assembly so printing never depends on the server's installed fonts (OFL, see <c>Fonts/OFL.txt</c>).
/// </summary>
public static class PrintFonts
{
    /// <summary>The family name stored in the font files.</summary>
    public const string Family = "IBM Plex Sans Arabic";

    private static readonly string[] Files = ["IBMPlexSansArabic-Regular.ttf", "IBMPlexSansArabic-Bold.ttf"];

    private static readonly Lazy<bool> Registered = new(Register, LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>Registers the font files with QuestPDF once per process; safe to call from any thread.</summary>
    public static void EnsureRegistered() => _ = Registered.Value;

    private static bool Register()
    {
        var assembly = typeof(PrintFonts).Assembly;
        var resources = assembly.GetManifestResourceNames();
        foreach (var file in Files)
        {
            var resource = resources.Single(name => name.EndsWith(file, StringComparison.Ordinal));
            using var stream = assembly.GetManifestResourceStream(resource)
                ?? throw new InvalidOperationException($"Embedded font {file} is missing.");
            FontManager.RegisterFont(stream);
        }

        return true;
    }
}
