using Application.DTOs.Files;
using Application.DTOs.Import;
using Domain.Common;

namespace Application.Services.contract.Import;

/// <summary>
/// The import engine (FE-S4, D60–D62): reads an .xlsx (ClosedXML, at most 10 MB and
/// <see cref="ImportLimits.MaxRows"/> rows), matches the columns by their Arabic or English header,
/// and runs a module's <see cref="IImportDefinition{TRow}"/>. Nothing is kept between the review
/// and «ضيف السليمين»: the browser sends the same file again and it is checked again (D61).
/// </summary>
/// <remarks>
/// File failures are 400 with <c>File.Empty</c>, <c>File.TooLarge</c>, <c>Import.NotExcel</c>,
/// <c>Import.MissingColumns</c>, <c>Import.NoRows</c> or <c>Import.TooManyRows</c>.
/// </remarks>
public interface IImportService
{
    /// <summary>Reads and checks the file; every row comes back with its errors (screen 74).</summary>
    /// <param name="definition">The module's import.</param>
    /// <param name="file">The uploaded file.</param>
    /// <param name="cancellationToken">Cancels reading and the module's checks.</param>
    Task<Result<ImportPreviewDto>> PreviewAsync<TRow>(IImportDefinition<TRow> definition, AttachmentUpload file, CancellationToken cancellationToken = default)
        where TRow : class;

    /// <summary>
    /// Checks the file again and saves its valid rows in one transaction (D62); the invalid rows
    /// come back as skipped. No valid row is 400 <c>Import.NothingValid</c>. A failure while saving
    /// rolls everything back and is rethrown (D24).
    /// </summary>
    /// <param name="definition">The module's import.</param>
    /// <param name="file">The same file as the review.</param>
    /// <param name="cancellationToken">Cancels reading, checks and the save.</param>
    Task<Result<ImportResultDto>> ImportAsync<TRow>(IImportDefinition<TRow> definition, AttachmentUpload file, CancellationToken cancellationToken = default)
        where TRow : class;

    /// <summary>
    /// The file's bad rows only, under the template's headers, plus a «الأخطاء» column, so the user
    /// fixes them and uploads the file again. A file without errors is 400 <c>Import.NoErrors</c>.
    /// </summary>
    /// <param name="definition">The module's import.</param>
    /// <param name="file">The same file as the review.</param>
    /// <param name="cancellationToken">Cancels reading and the module's checks.</param>
    Task<Result<FileDownload>> ErrorsFileAsync<TRow>(IImportDefinition<TRow> definition, AttachmentUpload file, CancellationToken cancellationToken = default)
        where TRow : class;

    /// <summary>An empty .xlsx with the headers in the request's language (required ones marked «*») and text-formatted columns.</summary>
    /// <param name="definition">The module's import.</param>
    /// <param name="cancellationToken">Cancels reading the names the columns offer.</param>
    Task<Result<FileDownload>> TemplateAsync<TRow>(IImportDefinition<TRow> definition, CancellationToken cancellationToken = default) where TRow : class;
}
