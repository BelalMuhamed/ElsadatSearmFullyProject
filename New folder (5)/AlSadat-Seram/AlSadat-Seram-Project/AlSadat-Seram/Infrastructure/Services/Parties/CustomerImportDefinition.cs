using Application.Common;
using Application.Common.Import;
using Application.DTOs.Audit;
using Application.DTOs.FinanceDtos;
using Application.Services.contract.AuditTrail;
using Application.Services.contract.Finance;
using Application.Services.contract.Import;
using Domain.Common;
using Domain.Entities;
using Domain.Entities.Loyalty;
using Domain.Entities.Users;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace Infrastructure.Services.Parties;

/// <summary>A customer read from the file; an empty discount follows the general one (D158).</summary>
public sealed record ImportedCustomer(
    ImportedParty Party, CustomerType Type, decimal? FirstDiscount, decimal? SecondDiscount, decimal? ThirdDiscount);

/// <summary>
/// Importing customers (contract M5 §2.4): each valid row gets what the form gives one — the login with its
/// first password (D17), the chart account, the wallet and the change-log line.
/// </summary>
public sealed class CustomerImportDefinition(
    AppDbContext context,
    IAccountService accounts,
    IAuditTrail auditTrail,
    UserManager<ApplicationUser> userManager) : IImportDefinition<ImportedCustomer>
{
    /// <summary>Column keys besides the shared ones.</summary>
    public const string TypeColumn = "type";
    public const string FirstDiscountColumn = "firstDiscount";
    public const string SecondDiscountColumn = "secondDiscount";
    public const string ThirdDiscountColumn = "thirdDiscount";

    private const string Columns = "Customers.Column";
    private const string TypeKeyPrefix = "CustomerType.";
    private const decimal MaxDiscount = 100;
    private const int DiscountDecimals = 2;

    /// <inheritdoc />
    public string FileNamePrefix => "customers";

    /// <inheritdoc />
    public string TitleKey => "Customers.Title";

    /// <inheritdoc />
    public IReadOnlyList<ImportField> Fields { get; } =
    [
        PartyImport.Name(Columns),
        PartyImport.Phone(Columns),
        new(TypeColumn, $"{Columns}.{TypeColumn}", Required: true, [.. Enum.GetNames<CustomerType>().Select(t => TypeKeyPrefix + t)]),
        .. PartyImport.Place(Columns),
        new(FirstDiscountColumn, "Customers.Import.firstDiscount", Required: false),
        new(SecondDiscountColumn, "Customers.Import.secondDiscount", Required: false),
        new(ThirdDiscountColumn, "Customers.Import.thirdDiscount", Required: false),
    ];

    /// <inheritdoc />
    public async Task<IReadOnlyList<ImportList>> ListsAsync(string language, CancellationToken cancellationToken)
        => (await PartyRegions.LoadAsync(context, cancellationToken)).Lists(language);

    /// <inheritdoc />
    public ImportedCustomer? Parse(ImportRowContext row)
    {
        var type = row.Option(TypeColumn)?[TypeKeyPrefix.Length..];
        var first = Discount(row, FirstDiscountColumn);
        var second = Discount(row, SecondDiscountColumn);
        var third = Discount(row, ThirdDiscountColumn);
        return PartyImport.Parse(row, PhoneNumbers.IsMobile, "Party.InvalidPhone") is { } party && type is not null
            ? new ImportedCustomer(party, Enum.Parse<CustomerType>(type), first, second, third)
            : null;
    }

    /// <inheritdoc />
    public async Task CheckAsync(IReadOnlyList<ImportCandidate<ImportedCustomer>> rows, CancellationToken cancellationToken)
    {
        var phones = rows.Select(r => r.Value.Party.Phone).Distinct().ToList();
        var owners = await PhoneOwnersAsync(phones, cancellationToken);
        var regions = await PartyRegions.LoadAsync(context, cancellationToken);
        foreach (var (row, customer) in rows)
        {
            regions.Resolve(row, customer.Party);
            if (!owners.TryGetValue(customer.Party.Phone, out var name))
                continue;
            if (name is null)
                row.AddError(PartyImport.PhoneColumn, "Party.PhoneInUse");
            else
                row.AddError(PartyImport.PhoneColumn, "Customer.PhoneTaken", name);
        }
        PartyImport.MarkRepeated(rows, PartyImport.PhoneColumn, r => r.Party.Phone);
    }

    /// <inheritdoc />
    public async Task SaveAsync(IReadOnlyList<ImportedCustomer> rows, CancellationToken cancellationToken)
    {
        // Hashing a password is slow on purpose. All of them are done before the first write, on every
        // core, so nothing in the database stays locked meanwhile.
        var users = rows
            .AsParallel().AsOrdered().WithCancellation(cancellationToken)
            .Select(r => PhoneLogins.New(
                userManager, UserType.Customer, SeedPermissionCategory.Customer, r.Party.Name, r.Party.Phone, r.Party.CityId, r.Party.Address))
            .ToList();
        context.Users.AddRange(users);
        await context.SaveChangesAsync(cancellationToken);

        var accountIds = await accounts.CreatePartyAccountsAsync(
            PartyAccountParent.Customers, [.. rows.Select(r => r.Party.Name)], cancellationToken);
        var customers = rows.Select((row, i) => new Customer
        {
            UserId = users[i].Id,
            AccountId = accountIds[i],
            Type = row.Type,
            FirstDiscount = row.FirstDiscount,
            SecondDiscount = row.SecondDiscount,
            ThirdDiscount = row.ThirdDiscount,
            Wallet = new LoyaltyWallet()
        }).ToList();
        context.Customers.AddRange(customers);
        await context.SaveChangesAsync(cancellationToken);

        foreach (var (customer, row) in customers.Zip(rows))
            auditTrail.Record(new AuditEvent(AuditAreas.Customers, "Audit.CustomerCreated", nameof(Customer),
                customer.Id.ToString(CultureInfo.InvariantCulture), row.Party.Name));
        await context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Who uses each number, by the form's rule: any account with it as phone or username, named only when it
    /// is a customer. Two lookups, each on its own index: one query with both conditions scanned the table.
    /// </summary>
    private async Task<Dictionary<string, string?>> PhoneOwnersAsync(List<string> phones, CancellationToken cancellationToken)
    {
        var byPhone = await context.Users
            .AsNoTracking()
            .Where(u => phones.Contains(u.PhoneNumber!))
            .Select(u => new { Number = u.PhoneNumber!, u.FullName, IsCustomer = context.Customers.Any(c => c.UserId == u.Id) })
            .ToListAsync(cancellationToken);
        var byUserName = await context.Users
            .AsNoTracking()
            .Where(u => phones.Contains(u.NormalizedUserName!))
            .Select(u => new { Number = u.NormalizedUserName!, u.FullName, IsCustomer = context.Customers.Any(c => c.UserId == u.Id) })
            .ToListAsync(cancellationToken);

        var owners = new Dictionary<string, string?>();
        foreach (var owner in byPhone.Concat(byUserName))
            owners.TryAdd(owner.Number, owner.IsCustomer ? owner.FullName : null);
        return owners;
    }

    private static decimal? Discount(ImportRowContext row, string column)
        => row.Decimal(column, 0, MaxDiscount) is { } value ? Math.Round(value, DiscountDecimals) : null;
}
