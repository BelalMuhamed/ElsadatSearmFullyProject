using Application.Services.contract.LocalizationService;
using Application.Services.contract.Printing;
using Domain.Enums;
using QuestPDF.Fluent;

namespace Infrastructure.Printing;

/// <summary>What to print: the form, the document and the paper.</summary>
/// <param name="Template">The printed form.</param>
/// <param name="DocumentType">The kind of document.</param>
/// <param name="DocumentId">The document's id.</param>
/// <param name="DocumentNumber">The document's number, read from the database (never from the client).</param>
/// <param name="PaperSize">A4 or A5.</param>
public sealed record PrintJob(PrintTemplate Template, DocumentType DocumentType, int DocumentId, string DocumentNumber, PaperSize PaperSize);

/// <summary>A generated PDF.</summary>
/// <param name="Content">The PDF bytes.</param>
/// <param name="FileName">A download name, e.g. <c>INV-1040-A4.pdf</c>.</param>
public sealed record PrintedFile(byte[] Content, string FileName);

/// <summary>Prints a document with the shared header and footer and records it in the print history (F12).</summary>
public interface IDocumentPrinter
{
    /// <summary>
    /// Builds the context, lets <paramref name="compose"/> create the form's document, renders the
    /// PDF, and logs the print for the current user.
    /// </summary>
    /// <param name="job">The form, document and paper.</param>
    /// <param name="compose">Creates the form's document from the shared context.</param>
    /// <param name="cancellationToken">Cancels the reads and the log.</param>
    Task<PrintedFile> PrintAsync(PrintJob job, Func<PrintContext, PrintDocumentBase> compose,
        CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class DocumentPrinter(
    IPrintContextFactory contextFactory,
    IPrintLogService printLog,
    ILocalizationService localization) : IDocumentPrinter
{
    private const string PdfExtension = ".pdf";

    /// <summary>The message key of a form's title, e.g. <c>Print.Template.CustomerInvoice</c>.</summary>
    /// <param name="template">The form.</param>
    public static string TitleKey(PrintTemplate template) => $"Print.Template.{template}";

    /// <inheritdoc />
    public async Task<PrintedFile> PrintAsync(PrintJob job, Func<PrintContext, PrintDocumentBase> compose,
        CancellationToken cancellationToken = default)
    {
        var title = localization.Resolve(TitleKey(job.Template));
        var context = await contextFactory.CreateAsync(title, job.DocumentNumber, job.PaperSize, cancellationToken);
        var content = compose(context).GeneratePdf();

        await printLog.LogAsync(job.Template, job.DocumentType, job.DocumentId, job.PaperSize, cancellationToken);
        return new PrintedFile(content, $"{job.DocumentNumber}-{job.PaperSize}{PdfExtension}");
    }
}
