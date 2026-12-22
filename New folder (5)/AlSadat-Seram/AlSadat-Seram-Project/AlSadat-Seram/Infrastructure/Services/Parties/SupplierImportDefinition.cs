using Application.Common;
using Application.Common.Import;
using Application.DTOs.FinanceDtos;
using Application.Services.contract.Finance;
using Application.Services.contract.Import;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Parties;

/// <summary>Importing suppliers (contract M5 §2.4), each with its chart account. The change log follows the entity itself.</summary>
public sealed class SupplierImportDefinition(AppDbContext context, IAccountService accounts) : IImportDefinition<ImportedParty>
{
    private const string Columns = "Suppliers.Column";

    /// <inheritdoc />
    public string FileNamePrefix => "suppliers";

    /// <inheritdoc />
    public string TitleKey => "Suppliers.Title";

    /// <inheritdoc />
    public IReadOnlyList<ImportField> Fields { get; } =
        [PartyImport.Name(Columns), PartyImport.Phone(Columns), .. PartyImport.Place(Columns)];

    /// <inheritdoc />
    public async Task<IReadOnlyList<ImportList>> ListsAsync(string language, CancellationToken cancellationToken)
        => (await PartyRegions.LoadAsync(context, cancellationToken)).Lists(language);

    /// <inheritdoc />
    public ImportedParty? Parse(ImportRowContext row)
        => PartyImport.Parse(row, PhoneNumbers.IsMobileOrLandline, "Party.InvalidSupplierPhone");

    /// <inheritdoc />
    public async Task CheckAsync(IReadOnlyList<ImportCandidate<ImportedParty>> rows, CancellationToken cancellationToken)
    {
        var phones = rows.Select(r => r.Value.Phone).Distinct().ToList();
        var owners = await context.Suppliers
            .AsNoTracking()
            .Where(s => phones.Contains(s.Phone))
            .ToDictionaryAsync(s => s.Phone, s => s.Name, cancellationToken);

        var regions = await PartyRegions.LoadAsync(context, cancellationToken);
        foreach (var (row, supplier) in rows)
        {
            regions.Resolve(row, supplier);
            if (owners.TryGetValue(supplier.Phone, out var name))
                row.AddError(PartyImport.PhoneColumn, "Supplier.PhoneTaken", name);
        }
        PartyImport.MarkRepeated(rows, PartyImport.PhoneColumn, r => r.Phone);
    }

    /// <inheritdoc />
    public async Task SaveAsync(IReadOnlyList<ImportedParty> rows, CancellationToken cancellationToken)
    {
        var accountIds = await accounts.CreatePartyAccountsAsync(
            PartyAccountParent.Suppliers, [.. rows.Select(r => r.Name)], cancellationToken);
        context.Suppliers.AddRange(rows.Select((row, i) => new Supplier
        {
            Name = row.Name,
            Phone = row.Phone,
            CityId = row.CityId,
            Address = row.Address,
            AccountId = accountIds[i]
        }));
        await context.SaveChangesAsync(cancellationToken);
    }
}
