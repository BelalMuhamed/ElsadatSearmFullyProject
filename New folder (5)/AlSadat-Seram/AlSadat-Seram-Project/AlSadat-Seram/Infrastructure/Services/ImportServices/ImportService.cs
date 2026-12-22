using System.Globalization;
using System.Net;
using Application.Common;
using Application.Common.Import;
using Application.DTOs.Files;
using Application.DTOs.Import;
using Application.Services.contract.Import;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Domain.UnitOfWork.Contract;
using Infrastructure.Printing;

namespace Infrastructure.Services.ImportServices;

/// <inheritdoc />
public sealed class ImportService(
    ILocalizationService localization,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IImportService
{
    /// <summary>Returned for an empty upload (shared with attachments).</summary>
    public const string FileEmptyKey = "File.Empty";

    /// <summary>Returned for an upload over <see cref="ImportLimits.MaxBytes"/> (shared with attachments).</summary>
    public const string FileTooLargeKey = "File.TooLarge";

    private const string Extension = ".xlsx";
    private const string TemplateSuffix = "-template";
    private const string ErrorsSuffix = "-errors-";
    private const string FileStampFormat = "yyyyMMdd-HHmm";
    private const string NotInListKey = "Import.NotInList";
    private const string RequiredMark = " *";
    private const string FallbackFileName = "file.xlsx";
    private const string Arabic = "ar";
    private const string ArabicListSeparator = "، ";
    private const string ListSeparator = ", ";
    private const string ColumnSeparator = ": ";
    private const int CopyBufferBytes = 81920;

    /// <summary>A line break inside an Excel cell (Excel stores LF).</summary>
    private const string CellLineBreak = "\n";

    /// <inheritdoc />
    public async Task<Result<ImportPreviewDto>> PreviewAsync<TRow>(IImportDefinition<TRow> definition, AttachmentUpload file, CancellationToken cancellationToken = default)
        where TRow : class
    {
        var read = await CheckAsync(definition, file, cancellationToken);
        if (read.Failure is { } failure)
            return Fail<ImportPreviewDto, TRow>(failure);

        var rows = read.Rows.Select(ToDto).ToList();
        var valid = read.Valid.Count;
        return Result<ImportPreviewDto>.Success(new ImportPreviewDto(CleanFileName(file.FileName), Columns(definition), rows, valid, rows.Count - valid));
    }

    /// <inheritdoc />
    public async Task<Result<ImportResultDto>> ImportAsync<TRow>(IImportDefinition<TRow> definition, AttachmentUpload file, CancellationToken cancellationToken = default)
        where TRow : class
    {
        var read = await CheckAsync(definition, file, cancellationToken);
        if (read.Failure is { } failure)
            return Fail<ImportResultDto, TRow>(failure);
        if (read.Valid.Count == 0)
            return Result<ImportResultDto>.FailureKey(ImportErrorCodes.NothingValid);

        // D62: all valid rows or none. Join the caller's transaction when there is one.
        var ownTransaction = !unitOfWork.IsTransactionActive();
        if (ownTransaction)
            await unitOfWork.BeginTransactionAsync();
        try
        {
            await definition.SaveAsync([.. read.Valid.Select(c => c.Value)], cancellationToken);
            if (ownTransaction)
                await unitOfWork.CommitAsync();
        }
        catch
        {
            if (ownTransaction)
                await unitOfWork.RollbackAsync();
            throw;
        }

        var skipped = read.Rows.Where(r => !r.IsValid).Select(ToDto).ToList();
        return Result<ImportResultDto>.Success(new ImportResultDto(read.Valid.Count, skipped));
    }

    /// <inheritdoc />
    public async Task<Result<FileDownload>> ErrorsFileAsync<TRow>(IImportDefinition<TRow> definition, AttachmentUpload file, CancellationToken cancellationToken = default)
        where TRow : class
    {
        var read = await CheckAsync(definition, file, cancellationToken);
        if (read.Failure is { } failure)
            return Fail<FileDownload, TRow>(failure);

        var bad = read.Rows.Where(r => !r.IsValid).ToList();
        if (bad.Count == 0)
            return Result<FileDownload>.FailureKey(ImportErrorCodes.NoErrors);

        var fields = definition.Fields;
        var lines = bad.Select(row => new ImportErrorLine(
            [.. fields.Select(f => row.Text(f.Key))],
            fields.Select((f, i) => (f, i)).Where(x => row.HasError(x.f.Key)).Select(x => x.i).ToHashSet(),
            string.Join(CellLineBreak, row.Errors.Select(e => ErrorLine(definition, e))))).ToList();

        var content = ExcelImportWriter.Errors(localization.Resolve(definition.TitleKey), TemplateHeaders(definition),
            localization.Resolve(ImportErrorCodes.ErrorsHeader), lines, await ChoicesAsync(definition, cancellationToken), IsArabic);
        var stamp = CompanyClock.Now(timeProvider).ToString(FileStampFormat, CultureInfo.InvariantCulture);
        return Result<FileDownload>.Success(new FileDownload(content, $"{definition.FileNamePrefix}{ErrorsSuffix}{stamp}{Extension}", FileDownload.ExcelContentType));
    }

    /// <inheritdoc />
    public async Task<Result<FileDownload>> TemplateAsync<TRow>(IImportDefinition<TRow> definition, CancellationToken cancellationToken = default) where TRow : class
    {
        ArgumentNullException.ThrowIfNull(definition);
        var content = ExcelImportWriter.Template(localization.Resolve(definition.TitleKey), TemplateHeaders(definition),
            await ChoicesAsync(definition, cancellationToken), IsArabic);
        return Result<FileDownload>.Success(new FileDownload(content, $"{definition.FileNamePrefix}{TemplateSuffix}{Extension}", FileDownload.ExcelContentType));
    }

    /// <summary>What each column's cells choose from: its fixed words, or the names the module reads.</summary>
    private async Task<ImportChoices> ChoicesAsync<TRow>(IImportDefinition<TRow> definition, CancellationToken cancellationToken) where TRow : class
        => new(
            [.. definition.Fields.Select(f => f.OptionKeys?.Select(key => localization.Resolve(key)).ToList())],
            [.. definition.Fields.Select(f => f.Key)],
            await definition.ListsAsync(localization.CurrentLanguage, cancellationToken),
            localization.Resolve(NotInListKey));

    private bool IsArabic => localization.CurrentLanguage == Arabic;

    /// <summary>Reads the file, checks required cells, then runs the module's parse and batch checks.</summary>
    private async Task<CheckedFile<TRow>> CheckAsync<TRow>(IImportDefinition<TRow> definition, AttachmentUpload file, CancellationToken cancellationToken)
        where TRow : class
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(file);

        var content = await ReadAtMostAsync(file.Content, ImportLimits.MaxBytes, cancellationToken);
        if (content is null)
            return CheckedFile<TRow>.Fail(FileTooLargeKey);
        if (content.Length == 0)
            return CheckedFile<TRow>.Fail(FileEmptyKey);

        var headerTexts = definition.Fields.ToDictionary(f => f.Key, f => localization.AllTexts(f.HeaderKey));
        var sheet = ExcelImportReader.Read(content, definition.Fields, headerTexts);
        if (sheet.ErrorKey is { } errorKey)
        {
            object[] args = errorKey == ImportErrorCodes.MissingColumns
                ? [string.Join(IsArabic ? ArabicListSeparator : ListSeparator, sheet.MissingFields.Select(f => localization.Resolve(f.HeaderKey)))]
                : [];
            return CheckedFile<TRow>.Fail(errorKey, args);
        }

        var candidates = new List<ImportCandidate<TRow>>();
        foreach (var row in sheet.Rows)
        {
            foreach (var field in definition.Fields.Where(f => f.Required && row.Text(f.Key) is null))
                row.AddError(field.Key, ImportErrorCodes.Required, localization.Resolve(field.HeaderKey));

            foreach (var field in definition.Fields.Where(f => f.OptionKeys is not null))
                ReadOption(row, field);

            var value = definition.Parse(row);
            if (value is null && row.IsValid)
                throw new InvalidOperationException($"Import '{definition.FileNamePrefix}' returned no row for Excel row {row.Row} without adding an error.");
            if (value is not null && row.IsValid)
                candidates.Add(new ImportCandidate<TRow>(row, value));
        }

        if (candidates.Count > 0)
            await definition.CheckAsync(candidates, cancellationToken);

        return new CheckedFile<TRow>(null, sheet.Rows, [.. candidates.Where(c => c.Context.IsValid)]);
    }

    /// <summary>Finds the cell's word in the column's list, in either language, or adds the error.</summary>
    private void ReadOption(ImportRowContext row, ImportField field)
    {
        if (row.Text(field.Key) is not { } text)
            return;
        var word = OptionWord(text);
        if (field.OptionKeys!.FirstOrDefault(key => localization.AllTexts(key).Any(t => OptionWord(t) == word)) is { } option)
            row.SetOption(field.Key, option);
        else
            row.AddError(field.Key, ImportErrorCodes.NotAnOption,
                string.Join(IsArabic ? ArabicListSeparator : ListSeparator, field.OptionKeys!.Select(key => localization.Resolve(key))));

        // «موزع» is how people type «موزّع».
        static string OptionWord(string value) => NameMatching.Key(NameMatching.WithoutMarks(value));
    }

    private ImportRowDto ToDto(ImportRowContext row)
        => new(row.Row, row.Values, [.. row.Errors.Select(e => new ImportCellErrorDto(e.Column, localization.Resolve(e.MessageKey, [.. e.Args])))],
            row.IsValid && row.Note is { } note ? localization.Resolve(note.MessageKey, [.. note.Args]) : null);

    private List<ImportColumnDto> Columns<TRow>(IImportDefinition<TRow> definition) where TRow : class
        => [.. definition.Fields.Select(f => new ImportColumnDto(f.Key, localization.Resolve(f.HeaderKey), f.Required))];

    private List<string> TemplateHeaders<TRow>(IImportDefinition<TRow> definition) where TRow : class
        => [.. definition.Fields.Select(f => localization.Resolve(f.HeaderKey) + (f.Required ? RequiredMark : string.Empty))];

    /// <summary>«الموبايل: الرقم ناقص» for a cell error, the message alone for a row error.</summary>
    private string ErrorLine<TRow>(IImportDefinition<TRow> definition, ImportError error) where TRow : class
    {
        var message = localization.Resolve(error.MessageKey, [.. error.Args]);
        var field = definition.Fields.FirstOrDefault(f => f.Key == error.Column);
        return field is null ? message : localization.Resolve(field.HeaderKey) + ColumnSeparator + message;
    }

    private static Result<T> Fail<T, TRow>(CheckedFile<TRow>.FileFailure failure) where TRow : class
        => Result<T>.FailureKey(failure.Key, HttpStatusCode.BadRequest, failure.Args);

    /// <summary>The upload's bytes, or null when it is longer than <paramref name="maxBytes"/> (read stops there).</summary>
    private static async Task<byte[]?> ReadAtMostAsync(Stream source, long maxBytes, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[CopyBufferBytes];
        int read;
        while ((read = await source.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > maxBytes)
                return null;
            buffer.Write(chunk, 0, read);
        }

        return buffer.ToArray();
    }

    /// <summary>The name the browser sent, without folders; the review only shows it.</summary>
    private static string CleanFileName(string? fileName)
    {
        var name = (fileName ?? string.Empty).Split('/', '\\')[^1].Trim();
        if (name.Length == 0)
            return FallbackFileName;
        return name.Length > FileRules.MaxFileNameLength ? name[..FileRules.MaxFileNameLength] : name;
    }

    /// <summary>The read file: the failure, or every row and the valid candidates.</summary>
    private sealed record CheckedFile<TRow>(CheckedFile<TRow>.FileFailure? Failure, IReadOnlyList<ImportRowContext> Rows, IReadOnlyList<ImportCandidate<TRow>> Valid)
        where TRow : class
    {
        public sealed record FileFailure(string Key, object[] Args);

        public static CheckedFile<TRow> Fail(string key, params object[] args) => new(new FileFailure(key, args), [], []);
    }
}
