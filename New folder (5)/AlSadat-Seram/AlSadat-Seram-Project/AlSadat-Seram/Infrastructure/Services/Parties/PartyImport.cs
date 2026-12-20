using Application.Common;
using Application.Common.Import;
using Application.DTOs.Parties;
using Application.Services.contract.Import;

namespace Infrastructure.Services.Parties;

/// <summary>What a row of the customers, suppliers and plumbers files has in common.</summary>
/// <param name="Name">Trimmed.</param>
/// <param name="Phone">Normalized.</param>
/// <param name="Governorate">As written; only tells two cities of the same name apart.</param>
/// <param name="City">As written.</param>
/// <param name="Address">Free text.</param>
public sealed record ImportedParty(string Name, string Phone, string? Governorate, string? City, string? Address)
{
    /// <summary>The city found by <see cref="PartyRegions"/>; null when the file gives none.</summary>
    public int? CityId { get; set; }
}

/// <summary>The columns and checks the three imports share (contract M5 §2.4).</summary>
internal static class PartyImport
{
    public const string NameColumn = "name";
    public const string PhoneColumn = "phone";
    public const string GovernorateColumn = "governorate";
    public const string CityColumn = "city";
    public const string AddressColumn = "address";

    /// <summary>The columns under the list's own names, so an exported file can be imported somewhere else.</summary>
    /// <param name="prefix">The list's key prefix, e.g. <c>Customers.Column</c>.</param>
    public static ImportField Name(string prefix) => new(NameColumn, $"{prefix}.{NameColumn}", Required: true);

    /// <inheritdoc cref="Name" />
    public static ImportField Phone(string prefix) => new(PhoneColumn, $"{prefix}.{PhoneColumn}", Required: true);

    /// <inheritdoc cref="Name" />
    public static IReadOnlyList<ImportField> Place(string prefix) =>
    [
        new(GovernorateColumn, $"{prefix}.{GovernorateColumn}", Required: false),
        new(CityColumn, $"{prefix}.{CityColumn}", Required: false),
        new(AddressColumn, $"{prefix}.{AddressColumn}", Required: false)
    ];

    /// <summary>Reads the shared cells; null when the row has any error, its own columns included.</summary>
    /// <param name="row">The row; its other columns were read first.</param>
    /// <param name="isPhone">What the party's phone may be.</param>
    /// <param name="invalidPhoneKey">The message for any other.</param>
    public static ImportedParty? Parse(ImportRowContext row, Func<string, bool> isPhone, string invalidPhoneKey)
    {
        var name = row.Text(NameColumn, SaveCustomerRequest.NameMaxLength);
        var phone = ParsePhone(row, isPhone, invalidPhoneKey);
        var address = row.Text(AddressColumn, SaveCustomerRequest.AddressMaxLength);
        return row.IsValid && name is not null && phone is not null
            ? new ImportedParty(name, phone, row.Text(GovernorateColumn), row.Text(CityColumn), address)
            : null;
    }

    /// <summary>The phone as stored, or null with the error added (an empty cell already has its own).</summary>
    public static string? ParsePhone(ImportRowContext row, Func<string, bool> isPhone, string invalidPhoneKey)
    {
        if (row.Text(PhoneColumn) is not { } text)
            return null;
        var phone = PhoneNumbers.FromCell(text);
        if (isPhone(phone))
            return phone;
        row.AddError(PhoneColumn, invalidPhoneKey);
        return null;
    }

    /// <summary>Refuses the rows repeating a value of an earlier one; a null value is skipped.</summary>
    /// <param name="rows">The rows, in file order.</param>
    /// <param name="column">The value's column.</param>
    /// <param name="value">The value compared, ignoring case.</param>
    public static void MarkRepeated<TRow>(IReadOnlyList<ImportCandidate<TRow>> rows, string column, Func<TRow, string?> value)
    {
        var first = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var (row, parsed) in rows)
        {
            if (value(parsed) is { } key && !first.TryAdd(key, row.Row))
                row.AddError(column, ImportErrorCodes.DuplicateInFile, first[key]);
        }
    }
}
