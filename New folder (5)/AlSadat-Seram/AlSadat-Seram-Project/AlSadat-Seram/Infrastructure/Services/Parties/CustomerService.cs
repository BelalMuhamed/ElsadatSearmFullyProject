using Application.Common;
using Application.CommonPagination;
using Application.DTOs.Audit;
using Application.DTOs.Authorization;
using Application.DTOs.Export;
using Application.DTOs.Files;
using Application.DTOs.FinanceDtos;
using Application.DTOs.Parties;
using Application.DTOs.Users;
using Application.Services.contract.AuditTrail;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Export;
using Application.Services.contract.Finance;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Parties;
using Application.Services.contract.Users;
using Domain.Common;
using Domain.Entities;
using Domain.Entities.Loyalty;
using Domain.Entities.Users;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Services.AuthServices;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Net;

namespace Infrastructure.Services.Parties;

/// <inheritdoc cref="ICustomerService" />
public sealed class CustomerService(
    AppDbContext context,
    IAccountService accounts,
    IUserAdminService userAdmin,
    IExportService export,
    IAuditTrail auditTrail,
    ICurrentUserService currentUser,
    ILocalizationService localization,
    UserManager<ApplicationUser> userManager,
    TimeProvider clock) : ICustomerService
{
    private const string NotFound = "Customer.NotFound";
    private const string PhoneTaken = "Customer.PhoneTaken";
    private const string FileNamePrefix = "customers";
    private const int DiscountDecimals = 2;

    private bool CanSeeBalance => currentUser.HasPermission(SalesPermissions.CustomersViewBalance);

    /// <inheritdoc />
    public async Task<Result<PagedResult<CustomerListItemDto>>> ListAsync(CustomerListQuery query, CancellationToken cancellationToken = default)
    {
        var filters = query.Filters();
        if (filters.Balance is not null && !CanSeeBalance)
            return Result<PagedResult<CustomerListItemDto>>.FailureKey(ErrorCodes.PermissionDenied, HttpStatusCode.Forbidden);

        var page = await Rows(Filtered(filters))
            .Select(r => new CustomerListItemDto(r.Id, r.Name, r.Type, r.Phone, r.City, r.Balance, r.Status))
            .ToPagedResultAsync(query, cancellationToken);
        return Result<PagedResult<CustomerListItemDto>>.Success(page, HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<CustomerDetailsDto>> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var showBalance = CanSeeBalance;
        var en = LocalizedNames.IsEnglish(localization.CurrentLanguage);
        var row = await context.Customers
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new
            {
                c.Type,
                c.FirstDiscount,
                c.SecondDiscount,
                c.ThirdDiscount,
                c.CreatedAt,
                CreatedBy = context.Users.Where(u => u.Id == c.CreatedBy).Select(u => u.FullName).FirstOrDefault(),
                c.User.FullName,
                c.User.PhoneNumber,
                c.User.CityID,
                CityName = c.User.City == null ? null : en ? c.User.City.NameEn ?? c.User.City.NameAr : c.User.City.NameAr,
                GovernorateId = c.User.City == null ? (int?)null : c.User.City.GovernrateId,
                GovernorateName = c.User.City == null
                    ? null
                    : en ? c.User.City.Governrate.NameEn ?? c.User.City.Governrate.NameAr : c.User.City.Governrate.NameAr,
                c.User.Address,
                c.User.Status,
                c.User.SuspendedReason,
                c.User.LastLoginAt,
                Balance = !showBalance
                    ? (decimal?)null
                    : context.journalEntriesDetails
                        .Where(d => d.AccountId == c.AccountId && d.JournalEntry.Status == JournalEntryStatus.Posted)
                        .Sum(d => (decimal?)(d.Debit - d.Credit)) ?? 0m
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (row is null)
            return Result<CustomerDetailsDto>.FailureKey(NotFound, HttpStatusCode.NotFound);

        var general = await context.BillDiscounts
            .AsNoTracking()
            .OrderBy(b => b.Id)
            .Select(b => new { b.FirstDiscount, b.SecondDiscount, b.ThirdDiscount })
            .FirstOrDefaultAsync(cancellationToken);
        return Result<CustomerDetailsDto>.Success(new CustomerDetailsDto(
            id,
            row.FullName,
            row.Type,
            row.PhoneNumber!,
            row.GovernorateId,
            row.GovernorateName,
            row.CityID,
            row.CityName,
            row.Address,
            [
                Discount(1, row.FirstDiscount, general?.FirstDiscount),
                Discount(2, row.SecondDiscount, general?.SecondDiscount),
                Discount(3, row.ThirdDiscount, general?.ThirdDiscount)
            ],
            row.Balance,
            row.Status,
            row.SuspendedReason,
            row.LastLoginAt is { } at ? DateTime.SpecifyKind(at, DateTimeKind.Utc) : null,
            DateTime.SpecifyKind(row.CreatedAt, DateTimeKind.Utc),
            row.CreatedBy), HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> AddAsync(SaveCustomerRequest request, CancellationToken cancellationToken = default)
    {
        var phone = PhoneNumbers.Normalize(request.Phone);
        if (await CheckAsync(request, phone, existing: null, cancellationToken) is { } failure)
            return failure;

        var name = request.Name.Trim();
        var user = new ApplicationUser
        {
            FullName = name,
            Address = PartyQueries.Clean(request.Address),
            CityID = request.CityId,
            UserType = UserType.Customer,
            PermissionCategoryId = (int)SeedPermissionCategory.Customer,
            MustChangePassword = true,
            LockoutEnabled = true
        };
        SetPhone(user, phone);
        user.PasswordHash = userManager.PasswordHasher.HashPassword(user, InitialPasswordPolicy.Build(phone, name));

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            context.Users.Add(user);
            await context.SaveChangesAsync(cancellationToken);
            var customer = new Customer
            {
                UserId = user.Id,
                AccountId = await accounts.CreatePartyAccountAsync(PartyAccountParent.Customers, name, nameEn: null, cancellationToken),
                Wallet = new LoyaltyWallet()
            };
            Apply(customer, request);
            context.Customers.Add(customer);
            await context.SaveChangesAsync(cancellationToken);

            Record("Audit.CustomerCreated", customer.Id, name);
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Result<CreatedIdDto>.SuccessKey("Customer.Created", new CreatedIdDto(customer.Id), HttpStatusCode.Created);
        }
        catch (DbUpdateException ex) when (SqlErrors.IsUniqueViolation(ex))
        {
            await transaction.RollbackAsync(cancellationToken);
            if (await PhoneFailureAsync(phone, exceptUserId: null, cancellationToken) is { } taken)
                return taken;
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> UpdateAsync(int id, SaveCustomerRequest request, CancellationToken cancellationToken = default)
    {
        var customer = await context.Customers.Include(c => c.User).FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (customer is null)
            return Result<CreatedIdDto>.FailureKey(NotFound, HttpStatusCode.NotFound);

        var phone = PhoneNumbers.Normalize(request.Phone);
        if (await CheckAsync(request, phone, customer.User, cancellationToken) is { } failure)
            return failure;

        var user = customer.User;
        var name = request.Name.Trim();
        var before = await FieldsAsync(customer, cancellationToken);
        var renamed = user.FullName != name;
        var phoneChanged = user.PhoneNumber != phone;

        // They never signed in and still have the first password: it follows the corrected phone or name, or
        // nobody would know why they can't get in. A temporary password from the users screen stays.
        var firstPassword = InitialPasswordPolicy.Build(phone, name);
        var oldFirstPassword = InitialPasswordPolicy.Build(user.PhoneNumber!, user.FullName);
        var rebuildPassword = user.LastLoginAt is null && firstPassword != oldFirstPassword && user.PasswordHash is { } hash
            && userManager.PasswordHasher.VerifyHashedPassword(user, hash, oldFirstPassword) != PasswordVerificationResult.Failed;

        user.FullName = name;
        user.CityID = request.CityId;
        user.Address = PartyQueries.Clean(request.Address);
        Apply(customer, request);
        if (phoneChanged)
        {
            SetPhone(user, phone);
            await UserSessions.EndAllAsync(
                context, user, RevokedReason.LoginIdChanged, clock.GetUtcNow().UtcDateTime, currentUser.IpAddress, cancellationToken);
        }
        if (rebuildPassword)
            user.PasswordHash = userManager.PasswordHasher.HashPassword(user, firstPassword);

        var after = await FieldsAsync(customer, cancellationToken);
        var changes = before.Zip(after, (old, now) => new AuditFieldChange(old.Field, old.Value, now.Value))
            .Where(change => change.Old != change.New)
            .ToList();
        if (changes.Count > 0)
            Record("Audit.CustomerUpdated", id, name, changes: changes);

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            if (renamed)
                await accounts.RenamePartyAccountAsync(customer.AccountId, name, nameEn: null, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (SqlErrors.IsUniqueViolation(ex))
        {
            await transaction.RollbackAsync(cancellationToken);
            if (await PhoneFailureAsync(phone, user.Id, cancellationToken) is { } taken)
                return taken;
            throw;
        }
        return Result<CreatedIdDto>.SuccessKey(phoneChanged ? "Customer.SavedPhoneChanged" : "Customer.Saved", new CreatedIdDto(id));
    }

    /// <inheritdoc />
    public Task<Result<CreatedIdDto>> SuspendAsync(int id, SuspendUserRequest request, CancellationToken cancellationToken = default)
        => ChangeStatusAsync(id, userId => userAdmin.SuspendAsync(userId, request, cancellationToken),
            "Audit.CustomerSuspended", PartyQueries.Clean(request.reason), "Customer.Suspended", cancellationToken);

    /// <inheritdoc />
    public Task<Result<CreatedIdDto>> ReactivateAsync(int id, CancellationToken cancellationToken = default)
        => ChangeStatusAsync(id, userId => userAdmin.ReactivateAsync(userId, cancellationToken),
            "Audit.CustomerReactivated", note: null, "Customer.Reactivated", cancellationToken);

    /// <inheritdoc />
    public async Task<Result<CustomerPhoneOwnerDto?>> PhoneOwnerAsync(string? phone, int? exceptId, CancellationToken cancellationToken = default)
    {
        var exceptUserId = exceptId is { } id
            ? await context.Customers.Where(c => c.Id == id).Select(c => c.UserId).FirstOrDefaultAsync(cancellationToken)
            : null;
        return Result<CustomerPhoneOwnerDto?>.Success(
            await FindOwnerAsync(PhoneNumbers.Normalize(phone), exceptUserId, cancellationToken), HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<AccountStatementDto>> StatementAsync(int id, AccountStatementQuery query, CancellationToken cancellationToken = default)
        => await AccountIdAsync(id, cancellationToken) is { } accountId
            ? await accounts.GetStatementAsync(accountId, query.From, query.To, query, cancellationToken)
            : Result<AccountStatementDto>.FailureKey(NotFound, HttpStatusCode.NotFound);

    /// <inheritdoc />
    public async Task<Result<FileDownload>> ExportStatementAsync(int id, AccountStatementExportQuery query, CancellationToken cancellationToken = default)
        => await AccountIdAsync(id, cancellationToken) is { } accountId
            ? await accounts.ExportStatementAsync(accountId, query, cancellationToken)
            : Result<FileDownload>.FailureKey(NotFound, HttpStatusCode.NotFound);

    /// <inheritdoc />
    public async Task<Result<FileDownload>> PrintStatementAsync(int id, AccountStatementPrintQuery query, CancellationToken cancellationToken = default)
        => await AccountIdAsync(id, cancellationToken) is { } accountId
            ? await accounts.PrintStatementAsync(accountId, query, cancellationToken)
            : Result<FileDownload>.FailureKey(NotFound, HttpStatusCode.NotFound);

    /// <inheritdoc />
    public async Task<Result<FileDownload>> ExportAsync(CustomerExportQuery query, CancellationToken cancellationToken = default)
    {
        var filters = query.Filters();
        if (filters.Balance is not null && !CanSeeBalance)
            return Result<FileDownload>.FailureKey(ErrorCodes.PermissionDenied, HttpStatusCode.Forbidden);
        var keys = PartyQueries.Columns(query, CustomerExportColumns.All, out var unknown);
        if (unknown is not null)
            return Result<FileDownload>.FailureKey("Export.UnknownColumn", HttpStatusCode.BadRequest, unknown);
        if (!CanSeeBalance)
            keys.Remove(CustomerExportColumns.Balance);

        var ids = PartyQueries.Ids(query);
        var customers = Filtered(filters);
        var rowsQuery = ids.Count > 0
            ? Rows(customers.Where(c => ids.Contains(c.Id)))
            : PartyQueries.PageOf(Rows(customers), query);
        // One row past the limit is enough for the export service to refuse (D45).
        var rows = await rowsQuery.Take(ExportLimits.MaxRows + 1).ToListAsync(cancellationToken);

        var table = new ExportTable(
            localization.Resolve("Customers.Title"),
            FileNamePrefix,
            keys.Select(key => new ExportColumn(
                localization.Resolve($"Customers.Column.{key}"),
                key == CustomerExportColumns.Balance ? ExportColumnKind.Money : ExportColumnKind.Text)).ToList(),
            rows.Select(row => (IReadOnlyList<object?>)keys.Select(key => Cell(row, key)).ToList()).ToList(),
            await ExportFiltersAsync(filters, cancellationToken));
        return await export.ExportAsync(table, query.Format, cancellationToken);
    }

    private object? Cell(Row row, string key) => key switch
    {
        CustomerExportColumns.Name => row.Name,
        CustomerExportColumns.Type => localization.Resolve($"CustomerType.{row.Type}"),
        CustomerExportColumns.Phone => row.Phone,
        CustomerExportColumns.Governorate => row.Governorate,
        CustomerExportColumns.City => row.City,
        CustomerExportColumns.Address => row.Address,
        CustomerExportColumns.Balance => row.Balance,
        CustomerExportColumns.Status => localization.Resolve($"UserStatus.{row.Status}"),
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, "Unknown export column.")
    };

    /// <summary>The list's filters, shared with the export.</summary>
    private IQueryable<Customer> Filtered(CustomerFilters filters)
    {
        var customers = context.Customers.AsNoTracking();
        if (PartyQueries.Clean(filters.Search) is { } term)
        {
            var digits = PhoneNumbers.SearchText(term);
            customers = digits is null
                ? customers.Where(c => c.User.FullName.Contains(term))
                : customers.Where(c => c.User.FullName.Contains(term) || c.User.PhoneNumber!.Contains(digits));
        }
        if (filters.GovernorateId is { } governorateId)
            customers = customers.Where(c => c.User.City != null && c.User.City.GovernrateId == governorateId);
        if (filters.CityId is { } cityId)
            customers = customers.Where(c => c.User.CityID == cityId);
        if (filters.Type is { } type)
            customers = customers.Where(c => c.Type == type);
        if (filters.Status is { } status)
            customers = customers.Where(c => c.User.Status == status);

        if (filters.Balance is { } balance)
        {
            var withBalance = customers.Select(c => new
            {
                Customer = c,
                Balance = context.journalEntriesDetails
                    .Where(d => d.AccountId == c.AccountId && d.JournalEntry.Status == JournalEntryStatus.Posted)
                    .Sum(d => (decimal?)(d.Debit - d.Credit)) ?? 0m
            });
            customers = (balance switch
            {
                CustomerBalanceFilter.Owes => withBalance.Where(x => x.Balance > 0),
                CustomerBalanceFilter.Credit => withBalance.Where(x => x.Balance < 0),
                _ => withBalance.Where(x => x.Balance == 0)
            }).Select(x => x.Customer);
        }
        return customers;
    }

    /// <summary>The rows by name, projected in SQL; one query for the page, balances included.</summary>
    private IQueryable<Row> Rows(IQueryable<Customer> customers)
    {
        var showBalance = CanSeeBalance;
        var en = LocalizedNames.IsEnglish(localization.CurrentLanguage);
        return customers
            .OrderBy(c => c.User.FullName)
            .ThenBy(c => c.Id)
            .Select(c => new Row
            {
                Id = c.Id,
                Name = c.User.FullName,
                Type = c.Type,
                Phone = c.User.PhoneNumber!,
                Governorate = c.User.City == null
                    ? null
                    : en ? c.User.City.Governrate.NameEn ?? c.User.City.Governrate.NameAr : c.User.City.Governrate.NameAr,
                City = c.User.City == null ? null : en ? c.User.City.NameEn ?? c.User.City.NameAr : c.User.City.NameAr,
                Address = c.User.Address,
                Status = c.User.Status,
                Balance = !showBalance
                    ? null
                    : context.journalEntriesDetails
                        .Where(d => d.AccountId == c.AccountId && d.JournalEntry.Status == JournalEntryStatus.Posted)
                        .Sum(d => (decimal?)(d.Debit - d.Credit)) ?? 0m
            });
    }

    private static CustomerDiscountDto Discount(int order, decimal? special, float? general)
        => new(order, special, special ?? Math.Round((decimal)(general ?? 0f), DiscountDecimals));

    /// <summary>The first thing wrong with the request, or null.</summary>
    private async Task<Result<CreatedIdDto>?> CheckAsync(
        SaveCustomerRequest request, string phone, ApplicationUser? existing, CancellationToken cancellationToken)
    {
        if (!PhoneNumbers.IsMobile(phone))
            return Result<CreatedIdDto>.FailureKey("Party.InvalidPhone", HttpStatusCode.BadRequest);
        if (!await PartyQueries.IsCityAllowedAsync(context, request.CityId, existing?.CityID, cancellationToken))
            return Result<CreatedIdDto>.ValidationFailure(
                new Dictionary<string, string[]> { ["cityId"] = ["Common.InvalidValue"] });
        return await PhoneFailureAsync(phone, existing?.Id, cancellationToken);
    }

    private async Task<Result<CreatedIdDto>?> PhoneFailureAsync(string phone, string? exceptUserId, CancellationToken cancellationToken)
        => await FindOwnerAsync(phone, exceptUserId, cancellationToken) switch
        {
            null => null,
            { Name: { } name } => Result<CreatedIdDto>.FailureKey(PhoneTaken, HttpStatusCode.Conflict, name),
            _ => Result<CreatedIdDto>.FailureKey("Party.PhoneInUse", HttpStatusCode.Conflict)
        };

    /// <summary>The account using this number as its phone or its username; only a customer's is named.</summary>
    private async Task<CustomerPhoneOwnerDto?> FindOwnerAsync(string phone, string? exceptUserId, CancellationToken cancellationToken)
    {
        if (phone.Length == 0)
            return null;
        var owner = await context.Users
            .AsNoTracking()
            .Where(u => u.Id != exceptUserId && (u.PhoneNumber == phone || u.NormalizedUserName == phone))
            .OrderBy(u => u.PhoneNumber == phone ? 0 : 1)
            .Select(u => new { u.FullName, CustomerId = context.Customers.Where(c => c.UserId == u.Id).Select(c => (int?)c.Id).FirstOrDefault() })
            .FirstOrDefaultAsync(cancellationToken);
        return owner is null ? null : new CustomerPhoneOwnerDto(owner.CustomerId is null ? null : owner.FullName, owner.CustomerId);
    }

    /// <summary>The phone is also the login id (D17).</summary>
    private void SetPhone(ApplicationUser user, string phone)
    {
        user.PhoneNumber = phone;
        user.UserName = phone;
        user.NormalizedUserName = userManager.NormalizeName(phone);
    }

    private static void Apply(Customer customer, SaveCustomerRequest request)
    {
        customer.Type = request.Type!.Value;
        customer.FirstDiscount = Rounded(request.FirstDiscount);
        customer.SecondDiscount = Rounded(request.SecondDiscount);
        customer.ThirdDiscount = Rounded(request.ThirdDiscount);

        static decimal? Rounded(decimal? discount) => discount is { } value ? Math.Round(value, DiscountDecimals) : null;
    }

    /// <summary>
    /// Suspends or reactivates the customer's login with the users screen's own code, so both screens always
    /// agree (D157), and adds the customer's line to the change log in the same transaction.
    /// </summary>
    private async Task<Result<CreatedIdDto>> ChangeStatusAsync(
        int id, Func<string, Task<Result<UserListItemDto>>> change, string eventKey, string? note, string messageKey, CancellationToken cancellationToken)
    {
        var customer = await context.Customers
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new { c.UserId, c.User.FullName })
            .FirstOrDefaultAsync(cancellationToken);
        if (customer is null)
            return Result<CreatedIdDto>.FailureKey(NotFound, HttpStatusCode.NotFound);

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var changed = await change(customer.UserId);
        if (!changed.IsSuccess)
            return Result<CreatedIdDto>.FailureFrom(changed);

        Record(eventKey, id, customer.FullName, note);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey(messageKey, new CreatedIdDto(id));
    }

    private Task<int?> AccountIdAsync(int id, CancellationToken cancellationToken)
        => context.Customers.Where(c => c.Id == id).Select(c => (int?)c.AccountId).FirstOrDefaultAsync(cancellationToken);

    private void Record(string eventKey, int id, string name, string? note = null, IReadOnlyList<AuditFieldChange>? changes = null)
        => auditTrail.Record(new AuditEvent(
            AuditAreas.Customers, eventKey, nameof(Customer), id.ToString(CultureInfo.InvariantCulture), name, note, changes));

    /// <summary>What the change log compares, from both tables, always in the same order.</summary>
    private async Task<IReadOnlyList<(string Field, string? Value)>> FieldsAsync(Customer customer, CancellationToken cancellationToken)
    {
        var city = customer.User.CityID is { } cityId
            ? await context.City.Where(c => c.Id == cityId).Select(c => c.NameAr).FirstOrDefaultAsync(cancellationToken)
            : null;
        return
        [
            (nameof(ApplicationUser.FullName), customer.User.FullName),
            (nameof(ApplicationUser.PhoneNumber), customer.User.PhoneNumber),
            (nameof(Customer.Type), customer.Type.ToString()),
            (nameof(ApplicationUser.City), city),
            (nameof(ApplicationUser.Address), customer.User.Address),
            (nameof(Customer.FirstDiscount), Text(customer.FirstDiscount)),
            (nameof(Customer.SecondDiscount), Text(customer.SecondDiscount)),
            (nameof(Customer.ThirdDiscount), Text(customer.ThirdDiscount))
        ];

        static string? Text(decimal? discount) => discount?.ToString("0.##", CultureInfo.InvariantCulture);
    }

    /// <summary>The filters printed above the table.</summary>
    private async Task<IReadOnlyList<ExportFilter>> ExportFiltersAsync(CustomerFilters filters, CancellationToken cancellationToken)
    {
        var list = new List<ExportFilter>();
        if (PartyQueries.Clean(filters.Search) is { } search)
            list.Add(new ExportFilter(localization.Resolve("Parties.Filter.Search"), search));
        if (filters.Type is { } type)
            list.Add(new ExportFilter(Label(CustomerExportColumns.Type), localization.Resolve($"CustomerType.{type}")));
        list.AddRange(await PartyQueries.RegionFiltersAsync(context, localization, filters.GovernorateId, filters.CityId, cancellationToken));
        if (filters.Status is { } status)
            list.Add(new ExportFilter(Label(CustomerExportColumns.Status), localization.Resolve($"UserStatus.{status}")));
        if (filters.Balance is { } balance)
            list.Add(new ExportFilter(Label(CustomerExportColumns.Balance), localization.Resolve($"Customers.Balance.{balance}")));
        return list;

        string Label(string key) => localization.Resolve($"Customers.Column.{key}");
    }

    /// <summary>A customer as the list and the export read it.</summary>
    private sealed class Row
    {
        public required int Id { get; init; }
        public required string Name { get; init; }
        public required CustomerType Type { get; init; }
        public required string Phone { get; init; }
        public string? Governorate { get; init; }
        public string? City { get; init; }
        public string? Address { get; init; }
        public decimal? Balance { get; init; }
        public required UserStatus Status { get; init; }
    }
}
