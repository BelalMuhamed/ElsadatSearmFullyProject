using Application.Common;

namespace Application.DTOs.Import;

/// <summary>One column a module reads from an import file, in the template's order.</summary>
/// <param name="Key">Stable camelCase name; <see cref="ImportRowDto.Values"/> and <see cref="ImportCellErrorDto.Column"/> use it.</param>
/// <param name="Header">The header as written in the template, in the request's language («الموبايل»).</param>
/// <param name="Required">True when an empty cell makes the row invalid.</param>
public sealed record ImportColumnDto(string Key, string Header, bool Required);

/// <summary>Why a row can't be added.</summary>
/// <param name="Column">The column key; null when the whole row is wrong.</param>
/// <param name="Message">The reason in the request's language, e.g. «الرقم ناقص — لازم ١١ رقم».</param>
public sealed record ImportCellErrorDto(string? Column, string Message);

/// <summary>One data row of the file.</summary>
/// <param name="Row">The row number in Excel, so the user finds it in the file.</param>
/// <param name="Values">The cell text by column key; null for an empty cell.</param>
/// <param name="Errors">Empty when the row is valid.</param>
/// <param name="Note">What a valid row will change, e.g. «هيتغير من 58 لـ 60»; null when there is nothing to say.</param>
public sealed record ImportRowDto(int Row, IReadOnlyDictionary<string, string?> Values, IReadOnlyList<ImportCellErrorDto> Errors, string? Note = null);

/// <summary>The review of an uploaded file (screen 74, step 2): every row, valid or not.</summary>
/// <param name="FileName">The uploaded file's name, cleaned.</param>
/// <param name="Columns">The columns the module reads.</param>
/// <param name="Rows">Every data row, at most <see cref="ImportLimits.MaxRows"/>.</param>
/// <param name="ValidCount">Rows that «ضيف السليمين» would add.</param>
/// <param name="InvalidCount">Rows with at least one error.</param>
public sealed record ImportPreviewDto(
    string FileName,
    IReadOnlyList<ImportColumnDto> Columns,
    IReadOnlyList<ImportRowDto> Rows,
    int ValidCount,
    int InvalidCount);

/// <summary>The answer to «ضيف السليمين» (step 3).</summary>
/// <param name="Added">Rows added, all in one transaction (D62).</param>
/// <param name="Skipped">Rows not added because they had errors when the file was sent again (D61), with why.</param>
public sealed record ImportResultDto(int Added, IReadOnlyList<ImportRowDto> Skipped);

/// <summary>Limits of one import file (FE-S4).</summary>
public static class ImportLimits
{
    /// <summary>The biggest file accepted: the same 10 MB as an attachment.</summary>
    public const long MaxBytes = FileRules.MaxSizeBytes;

    /// <summary>The most data rows in one file: the same as an export (D45).</summary>
    public const int MaxRows = 5000;
}
