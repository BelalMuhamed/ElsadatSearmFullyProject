using System.Globalization;
using Application.DTOs.Export;

namespace Infrastructure.Services.ExportServices;

/// <summary>Reads an export cell value as its column's kind; a value of the wrong type is a bug in the calling module.</summary>
internal static class ExportValues
{
    /// <summary>The text of a <see cref="ExportColumnKind.Text"/> value.</summary>
    public static string AsText(object value)
        => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;

    /// <summary>The number of an <see cref="ExportColumnKind.Integer"/>, <see cref="ExportColumnKind.Money"/> or <see cref="ExportColumnKind.Quantity"/> value.</summary>
    public static decimal AsNumber(object value, ExportColumn column) => value switch
    {
        decimal d => d,
        int i => i,
        long l => l,
        short s => s,
        byte b => b,
        double d => (decimal)d,
        float f => (decimal)f,
        _ => throw WrongType(value, column)
    };

    /// <summary>The date of a <see cref="ExportColumnKind.Date"/> value (time dropped).</summary>
    public static DateTime AsDate(object value, ExportColumn column) => value switch
    {
        DateOnly d => d.ToDateTime(TimeOnly.MinValue),
        DateTime dt => dt.Date,
        _ => throw WrongType(value, column)
    };

    /// <summary>The stored UTC time of a <see cref="ExportColumnKind.DateTime"/> value.</summary>
    public static DateTime AsDateTime(object value, ExportColumn column) => value switch
    {
        DateTime dt => dt,
        DateTimeOffset dto => dto.UtcDateTime,
        _ => throw WrongType(value, column)
    };

    /// <summary>True when the column kind is summed and aligned as a number.</summary>
    public static bool IsNumeric(ExportColumnKind kind)
        => kind is ExportColumnKind.Integer or ExportColumnKind.Money or ExportColumnKind.Quantity;

    /// <summary>True when the number has no decimals.</summary>
    public static bool IsWhole(decimal value) => decimal.Truncate(value) == value;

    private static ArgumentException WrongType(object value, ExportColumn column)
        => new($"Export column '{column.Header}' ({column.Kind}) got a {value.GetType().Name}.");
}
