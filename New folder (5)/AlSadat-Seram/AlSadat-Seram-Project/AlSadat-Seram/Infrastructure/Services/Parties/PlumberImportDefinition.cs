using Application.Common;
using Application.Common.Import;
using Application.DTOs.Audit;
using Application.Services.contract.AuditTrail;
using Application.Services.contract.Import;
using Domain.Common;
using Domain.Entities;
using Domain.Entities.Loyalty;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace Infrastructure.Services.Parties;

/// <summary>A plumber read from the file.</summary>
public sealed record ImportedPlumber(ImportedParty Party, string? Specialty, string? LicenseNumber);

/// <summary>Importing plumbers (contract M5 §2.4), each with a wallet and without a login, as from the form.</summary>
public sealed class PlumberImportDefinition(AppDbContext context, IAuditTrail auditTrail) : IImportDefinition<ImportedPlumber>
{
    /// <summary>Column keys besides the shared ones.</summary>
    public const string SpecialtyColumn = "specialty";
    public const string LicenseNumberColumn = "licenseNumber";

    private const string Columns = "Plumbers.Column";

    /// <inheritdoc />
    public string FileNamePrefix => "plumbers";

    /// <inheritdoc />
    public string TitleKey => "Plumbers.Title";

    /// <inheritdoc />
    public IReadOnlyList<ImportField> Fields { get; } =
    [
        PartyImport.Name(Columns),
        PartyImport.Phone(Columns),
        .. PartyImport.Place(Columns),
        new(SpecialtyColumn, $"{Columns}.{SpecialtyColumn}", Required: false),
        new(LicenseNumberColumn, $"{Columns}.{LicenseNumberColumn}", Required: false),
    ];

    /// <inheritdoc />
    public async Task<IReadOnlyList<ImportList>> ListsAsync(string language, CancellationToken cancellationToken)
        => (await PartyRegions.LoadAsync(context, cancellationToken)).Lists(language);

    /// <inheritdoc />
    public ImportedPlumber? Parse(ImportRowContext row)
    {
        var specialty = row.Text(SpecialtyColumn, Plumber.SpecialtyMaxLength);
        var licenseNumber = row.Text(LicenseNumberColumn, Plumber.LicenseNumberMaxLength);
        return PartyImport.Parse(row, PhoneNumbers.IsMobile, "Party.InvalidPhone") is { } party
            ? new ImportedPlumber(party, specialty, licenseNumber)
            : null;
    }

    /// <inheritdoc />
    public async Task CheckAsync(IReadOnlyList<ImportCandidate<ImportedPlumber>> rows, CancellationToken cancellationToken)
    {
        var phones = rows.Select(r => r.Value.Party.Phone).Distinct().ToList();
        var phoneOwners = await context.Plumbers
            .AsNoTracking()
            .Where(p => phones.Contains(p.Phone))
            .ToDictionaryAsync(p => p.Phone, p => p.Name, cancellationToken);
        var licenses = rows.Select(r => r.Value.LicenseNumber).OfType<string>().Distinct().ToList();
        var licenseOwners = (await context.Plumbers
                .AsNoTracking()
                .Where(p => p.LicenseNumber != null && licenses.Contains(p.LicenseNumber))
                .Select(p => new { p.LicenseNumber, p.Name })
                .ToListAsync(cancellationToken))
            .ToDictionary(p => p.LicenseNumber!, p => p.Name, StringComparer.OrdinalIgnoreCase);

        var regions = await PartyRegions.LoadAsync(context, cancellationToken);
        foreach (var (row, plumber) in rows)
        {
            regions.Resolve(row, plumber.Party);
            if (phoneOwners.TryGetValue(plumber.Party.Phone, out var phoneOwner))
                row.AddError(PartyImport.PhoneColumn, "Plumber.PhoneTaken", phoneOwner);
            if (plumber.LicenseNumber is { } license && licenseOwners.TryGetValue(license, out var licenseOwner))
                row.AddError(LicenseNumberColumn, "Plumber.LicenseTaken", licenseOwner);
        }
        PartyImport.MarkRepeated(rows, PartyImport.PhoneColumn, r => r.Party.Phone);
        PartyImport.MarkRepeated(rows, LicenseNumberColumn, r => r.LicenseNumber);
    }

    /// <inheritdoc />
    public async Task SaveAsync(IReadOnlyList<ImportedPlumber> rows, CancellationToken cancellationToken)
    {
        var plumbers = rows.Select(row => new Plumber
        {
            Name = row.Party.Name,
            Phone = row.Party.Phone,
            CityId = row.Party.CityId,
            Address = row.Party.Address,
            Specialty = row.Specialty,
            LicenseNumber = row.LicenseNumber,
            Wallet = new LoyaltyWallet()
        }).ToList();
        context.Plumbers.AddRange(plumbers);
        await context.SaveChangesAsync(cancellationToken);

        foreach (var plumber in plumbers)
            auditTrail.Record(new AuditEvent(AuditAreas.Plumbers, "Audit.PlumberCreated", nameof(Plumber),
                plumber.Id.ToString(CultureInfo.InvariantCulture), plumber.Name));
        await context.SaveChangesAsync(cancellationToken);
    }
}
