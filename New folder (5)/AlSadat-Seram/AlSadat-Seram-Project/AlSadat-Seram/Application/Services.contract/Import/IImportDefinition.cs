using Application.Common.Import;

namespace Application.Services.contract.Import;

/// <summary>One column of a module's import.</summary>
/// <param name="Key">Stable camelCase name, e.g. <c>phone</c>.</param>
/// <param name="HeaderKey">The header's key in LocalizationResources; the file may use its Arabic or English text.</param>
/// <param name="Required">True when an empty cell makes the row invalid (the engine adds the error).</param>
/// <param name="OptionKeys">
/// When the cell holds one of a few words: each word's key in LocalizationResources. The template offers
/// them as a list, the engine refuses anything else, and <c>Parse</c> reads the key with <c>row.Option</c>.
/// </param>
public sealed record ImportField(string Key, string HeaderKey, bool Required, IReadOnlyList<string>? OptionKeys = null);

/// <summary>A row that passed <see cref="IImportDefinition{TRow}.Parse"/>, with what the module built from it.</summary>
/// <param name="Context">The row; add errors to it to refuse it.</param>
/// <param name="Value">The module's row.</param>
public sealed record ImportCandidate<TRow>(ImportRowContext Context, TRow Value);

/// <summary>
/// What a module imports (FE-S4, D60): its columns, how one row is read, the checks against the
/// database for all rows at once, and how the valid rows are saved. The engine
/// (<see cref="IImportService"/>) reads the file, checks required cells, runs these, and answers.
/// </summary>
/// <typeparam name="TRow">The module's row, e.g. a new customer.</typeparam>
public interface IImportDefinition<TRow> where TRow : class
{
    /// <summary>ASCII start of the file names, e.g. <c>customers</c> → <c>customers-template.xlsx</c>.</summary>
    string FileNamePrefix { get; }

    /// <summary>The sheet name's key in LocalizationResources, e.g. «العملاء».</summary>
    string TitleKey { get; }

    /// <summary>The columns, in the template's order.</summary>
    IReadOnlyList<ImportField> Fields { get; }

    /// <summary>The names the template and the errors file offer from the database; none by default.</summary>
    /// <param name="language">The file's language, <c>ar</c> or <c>en</c>.</param>
    /// <param name="cancellationToken">Cancels the database reads.</param>
    Task<IReadOnlyList<ImportList>> ListsAsync(string language, CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<ImportList>>([]);

    /// <summary>
    /// Reads one row: checks each cell (adding errors to <paramref name="row"/>) and returns the
    /// module's row, or null when the row has errors. No database calls here.
    /// </summary>
    /// <param name="row">The row's cells and errors (empty required cells already have their error).</param>
    TRow? Parse(ImportRowContext row);

    /// <summary>
    /// Checks the parsed rows against each other and the database in one batch (repeated phone,
    /// unknown city); adds errors to the rows it refuses.
    /// </summary>
    /// <param name="rows">The rows without errors so far.</param>
    /// <param name="cancellationToken">Cancels the database reads.</param>
    Task CheckAsync(IReadOnlyList<ImportCandidate<TRow>> rows, CancellationToken cancellationToken);

    /// <summary>Saves the valid rows. Runs inside the one transaction the engine opens and commits (D62).</summary>
    /// <param name="rows">The valid rows.</param>
    /// <param name="cancellationToken">Cancels the save.</param>
    Task SaveAsync(IReadOnlyList<TRow> rows, CancellationToken cancellationToken);
}
