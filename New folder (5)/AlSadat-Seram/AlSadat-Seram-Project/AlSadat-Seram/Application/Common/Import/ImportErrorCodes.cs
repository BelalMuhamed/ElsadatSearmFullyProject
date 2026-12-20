namespace Application.Common.Import;

/// <summary>Message keys of the import engine (FE-S4); each has an ar + en text in LocalizationResources.</summary>
public static class ImportErrorCodes
{
    /// <summary>The upload is not an .xlsx workbook.</summary>
    public const string NotExcel = "Import.NotExcel";

    /// <summary>Required columns were not found; arg 0 = their headers.</summary>
    public const string MissingColumns = "Import.MissingColumns";

    /// <summary>The sheet has no data rows.</summary>
    public const string NoRows = "Import.NoRows";

    /// <summary>More than <c>ImportLimits.MaxRows</c> data rows.</summary>
    public const string TooManyRows = "Import.TooManyRows";

    /// <summary>«ضيف السليمين» with no valid row.</summary>
    public const string NothingValid = "Import.NothingValid";

    /// <summary>The errors file was asked for a file without errors.</summary>
    public const string NoErrors = "Import.NoErrors";

    /// <summary>An empty required cell; arg 0 = the column header.</summary>
    public const string Required = "Import.Required";

    /// <summary>Text longer than allowed; arg 0 = the maximum.</summary>
    public const string TooLong = "Import.TooLong";

    /// <summary>Not a number.</summary>
    public const string NotANumber = "Import.NotANumber";

    /// <summary>A number with a fraction where a whole number is needed.</summary>
    public const string NotAWholeNumber = "Import.NotAWholeNumber";

    /// <summary>A number outside its range; args 0 and 1 = the bounds.</summary>
    public const string OutOfRange = "Import.OutOfRange";

    /// <summary>The same value as an earlier row of the file; arg 0 = that row.</summary>
    public const string DuplicateInFile = "Import.DuplicateInFile";

    /// <summary>A quantity with more than three decimals (D124).</summary>
    public const string TooManyDecimals = "Import.TooManyDecimals";

    /// <summary>An amount with more than two decimals.</summary>
    public const string TooManyMoneyDecimals = "Import.TooManyMoneyDecimals";

    /// <summary>A word outside the column's fixed list; arg 0 = the list.</summary>
    public const string NotAnOption = "Import.NotAnOption";

    /// <summary>The header of the extra column in the errors file («الأخطاء»).</summary>
    public const string ErrorsHeader = "Import.ErrorsHeader";
}
