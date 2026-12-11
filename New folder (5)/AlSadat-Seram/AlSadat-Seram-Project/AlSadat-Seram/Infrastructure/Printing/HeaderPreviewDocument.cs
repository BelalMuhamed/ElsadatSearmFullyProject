using QuestPDF.Infrastructure;

namespace Infrastructure.Printing;

/// <summary>An empty page with the shared header and footer: the live preview of screen 75 (contract M2 §2.2).</summary>
/// <param name="context">The unsaved company details.</param>
internal sealed class HeaderPreviewDocument(PrintContext context) : PrintDocumentBase(context)
{
    /// <inheritdoc />
    protected override void ComposeBody(IContainer container)
    {
        // The header is what the screen shows.
    }
}
