using System.Globalization;
using System.Text;

namespace Application.Common.Import;

/// <summary>Why a row can't be added: a message key and its args, put in the reader's language by the import service.</summary>
/// <param name="Column">The column key; null when the whole row is wrong.</param>
/// <param name="MessageKey">A key in LocalizationResources.</param>
/// <param name="Args">The values for the key's placeholders.</param>
public sealed record ImportError(string? Column, string MessageKey, IReadOnlyList<object> Args);

/// <summary>A remark on a valid row.</summary>
/// <param name="MessageKey">The text's key in LocalizationResources.</param>
/// <param name="Args">The values for its placeholders.</param>
public sealed record ImportNote(string MessageKey, IReadOnlyList<object> Args);

/// <summary>
/// One data row of an uploaded file while a module reads it (FE-S4, D60): the cell texts by column
/// key and the errors found so far. The number helpers accept Arabic or Latin digits and thousands
/// separators, and add the error themselves.
/// </summary>
public sealed class ImportRowContext
{
    private const string ArabicDecimalSeparator = "٫";
    private const string ArabicThousandsSeparator = "٬";
    private const string LatinThousandsSeparator = ",";
    private const string NoBreakSpace = " ";
    private const string DecimalPoint = ".";

    private readonly List<ImportError> _errors = [];
    private readonly Dictionary<string, string> _options = [];

    /// <summary>Creates the row as read from the file.</summary>
    /// <param name="row">The row number in Excel.</param>
    /// <param name="values">The trimmed cell text by column key; null for an empty cell.</param>
    public ImportRowContext(int row, IReadOnlyDictionary<string, string?> values)
    {
        Row = row;
        Values = values;
    }

    /// <summary>The row number in Excel.</summary>
    public int Row { get; }

    /// <summary>The cell text by column key; null for an empty cell.</summary>
    public IReadOnlyDictionary<string, string?> Values { get; }

    /// <summary>The errors found so far.</summary>
    public IReadOnlyList<ImportError> Errors => _errors;

    /// <summary>True while the row has no error.</summary>
    public bool IsValid => _errors.Count == 0;

    /// <summary>The cell text, or null when empty.</summary>
    /// <param name="column">The column key.</param>
    public string? Text(string column) => Values.TryGetValue(column, out var value) ? value : null;

    /// <summary>The cell text, or null (with <see cref="ImportErrorCodes.TooLong"/>) when it is longer than <paramref name="maxLength"/>.</summary>
    /// <param name="column">The column key.</param>
    /// <param name="maxLength">The most characters allowed.</param>
    public string? Text(string column, int maxLength)
    {
        var text = Text(column);
        if (text is null || text.Length <= maxLength)
            return text;

        AddError(column, ImportErrorCodes.TooLong, maxLength);
        return null;
    }

    /// <summary>The message key of the word chosen in a column with a fixed list; null when empty or not in the list.</summary>
    /// <param name="column">The column key.</param>
    public string? Option(string column) => _options.GetValueOrDefault(column);

    /// <summary>Sets <see cref="Option"/>; the engine calls it before the module parses the row.</summary>
    /// <param name="column">The column key.</param>
    /// <param name="optionKey">The word's key in LocalizationResources.</param>
    public void SetOption(string column, string optionKey) => _options[column] = optionKey;

    /// <summary>
    /// A whole number between <paramref name="min"/> and <paramref name="max"/>; null when the cell
    /// is empty or wrong (the error is added).
    /// </summary>
    /// <param name="column">The column key.</param>
    /// <param name="min">The smallest value allowed.</param>
    /// <param name="max">The biggest value allowed.</param>
    public int? Integer(string column, int min, int max)
    {
        var text = Text(column);
        if (text is null)
            return null;
        if (!TryParse(text, out var value))
        {
            AddError(column, ImportErrorCodes.NotANumber);
            return null;
        }
        if (value != decimal.Truncate(value))
        {
            AddError(column, ImportErrorCodes.NotAWholeNumber);
            return null;
        }

        return InRange(column, value, min, max) ? (int)value : null;
    }

    /// <summary>
    /// A number between <paramref name="min"/> and <paramref name="max"/>; null when the cell is
    /// empty or wrong (the error is added).
    /// </summary>
    /// <param name="column">The column key.</param>
    /// <param name="min">The smallest value allowed.</param>
    /// <param name="max">The biggest value allowed.</param>
    public decimal? Decimal(string column, decimal min, decimal max)
    {
        var text = Text(column);
        if (text is null)
            return null;
        if (!TryParse(text, out var value))
        {
            AddError(column, ImportErrorCodes.NotANumber);
            return null;
        }

        return InRange(column, value, min, max) ? value : null;
    }

    /// <summary>Marks the row invalid.</summary>
    /// <param name="column">The column key; null for the whole row.</param>
    /// <param name="messageKey">A key in LocalizationResources.</param>
    /// <param name="args">The values for the key's placeholders.</param>
    public void AddError(string? column, string messageKey, params object[] args)
        => _errors.Add(new ImportError(column, messageKey, args));

    /// <summary>What saving this valid row will do, shown in the review («هيتغير من 58 لـ 60»); null = nothing special.</summary>
    public ImportNote? Note { get; private set; }

    /// <summary>Sets <see cref="Note"/>; the row stays valid.</summary>
    /// <param name="messageKey">A key in LocalizationResources.</param>
    /// <param name="args">The values for the key's placeholders.</param>
    public void SetNote(string messageKey, params object[] args) => Note = new ImportNote(messageKey, args);

    /// <summary>True when the column already has an error.</summary>
    /// <param name="column">The column key.</param>
    public bool HasError(string column) => _errors.Exists(error => error.Column == column);

    /// <summary>Turns Arabic-Indic and Persian digits into Latin ones («١٢٣» → «123»); other characters stay.</summary>
    /// <param name="text">The text.</param>
    public static string LatinDigits(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var builder = new StringBuilder(text.Length);
        foreach (var c in text)
        {
            var digit = CharUnicodeInfo.GetDecimalDigitValue(c);
            builder.Append(digit >= 0 && !char.IsAscii(c) ? (char)('0' + digit) : c);
        }

        return builder.ToString();
    }

    private static bool TryParse(string text, out decimal value)
    {
        var clean = LatinDigits(text)
            .Replace(ArabicDecimalSeparator, DecimalPoint, StringComparison.Ordinal)
            .Replace(ArabicThousandsSeparator, string.Empty, StringComparison.Ordinal)
            .Replace(LatinThousandsSeparator, string.Empty, StringComparison.Ordinal)
            .Replace(NoBreakSpace, string.Empty, StringComparison.Ordinal)
            .Trim();
        return decimal.TryParse(clean, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value);
    }

    private bool InRange(string column, decimal value, decimal min, decimal max)
    {
        if (value >= min && value <= max)
            return true;

        AddError(column, ImportErrorCodes.OutOfRange, min, max);
        return false;
    }
}

/// <summary>Checks across the rows of one file.</summary>
public static class ImportRows
{
    /// <summary>
    /// Adds <see cref="ImportErrorCodes.DuplicateInFile"/> to every row whose value in
    /// <paramref name="column"/> already appeared in an earlier row (empty cells are skipped).
    /// </summary>
    /// <param name="rows">The rows, in file order.</param>
    /// <param name="column">The column key, e.g. the phone.</param>
    /// <param name="normalize">Optional: turns a value into the form compared (e.g. digits only).</param>
    public static void MarkDuplicates(IEnumerable<ImportRowContext> rows, string column, Func<string, string>? normalize = null)
    {
        ArgumentNullException.ThrowIfNull(rows);
        var firstRow = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows)
        {
            if (row.Text(column) is not { } text)
                continue;

            var key = normalize?.Invoke(text) ?? text;
            if (firstRow.TryGetValue(key, out var first))
                row.AddError(column, ImportErrorCodes.DuplicateInFile, first);
            else
                firstRow[key] = row.Row;
        }
    }
}
