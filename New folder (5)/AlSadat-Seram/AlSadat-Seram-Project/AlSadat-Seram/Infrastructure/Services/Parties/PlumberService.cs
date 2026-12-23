using Application.Common;
using Application.CommonPagination;
using Application.DTOs.Audit;
using Application.DTOs.Authorization;
using Application.DTOs.Export;
using Application.DTOs.Files;
using Application.DTOs.Parties;
using Application.DTOs.Users;
using Application.Services.contract.AuditTrail;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Export;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Parties;
using Application.Services.contract.Users;
using Domain.Common;
using Domain.Entities;
using Domain.Entities.Loyalty;
using Domain.Entities.Users;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Net;

namespace Infrastructure.Services.Parties;

/// <inheritdoc cref="IPlumberService" />
public sealed class PlumberService(
    AppDbContext context,
    IUserAdminService userAdmin,
    IExportService export,
    IAuditTrail auditTrail,
    ICurrentUserService currentUser,
    ILocalizationService localization,
    UserManager<ApplicationUser> userManager,
    TimeProvider clock) : IPlumberService
{
    private const string NotFound = "Plumber.NotFound";
    private const string Saved = "Plumber.Saved";
    private const string HasAccount = "Plumber.HasAccount";
    private const string PhoneHasAccount = "Plumber.PhoneHasAccount";
    private const string Inactive = "Plumber.Inactive";
    private const string FileNamePrefix = "plumbers";

    /// <inheritdoc />
    public async Task<Result<PagedResult<PlumberListItemDto>>> ListAsync(PlumberListQuery query, CancellationToken cancellationToken = default)
        => Result<PagedResult<PlumberListItemDto>>.Success(
            await Rows(Filtered(query.Filters()))
                .Select(r => new PlumberListItemDto(r.Id, r.Name, r.Phone, r.Specialty, r.City, r.Points, r.HasAccount, r.IsActive))
                .ToPagedResultAsync(query, cancellationToken),
            HttpStatusCode.OK);

    /// <inheritdoc />
    public async Task<Result<PlumberDetailsDto>> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var en = LocalizedNames.IsEnglish(localization.CurrentLanguage);
        var row = await context.Plumbers
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new
            {
                Plumber = p,
                GovernorateId = p.City == null ? (int?)null : p.City.GovernrateId,
                GovernorateName = p.City == null
                    ? null
                    : en ? p.City.Governrate.NameEn ?? p.City.Governrate.NameAr : p.City.Governrate.NameAr,
                CityName = p.City == null ? null : en ? p.City.NameEn ?? p.City.NameAr : p.City.NameAr,
                p.Wallet.Points,
                CreatedBy = context.Users.Where(u => u.Id == p.CreatedBy).Select(u => u.FullName).FirstOrDefault()
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (row is null)
            return Result<PlumberDetailsDto>.FailureKey(NotFound, HttpStatusCode.NotFound);

        var plumber = row.Plumber;
        var blocked = await AccountRefusalAsync(plumber, cancellationToken);
        return Result<PlumberDetailsDto>.Success(new PlumberDetailsDto(
            id,
            plumber.Name,
            plumber.Phone,
            row.GovernorateId,
            row.GovernorateName,
            plumber.CityId,
            row.CityName,
            plumber.Address,
            plumber.Specialty,
            plumber.LicenseNumber,
            row.Points,
            plumber.UserId is not null,
            blocked is null,
            blocked is null ? null : localization.Resolve(blocked, plumber.Name),
            plumber.IsActive,
            DateTime.SpecifyKind(plumber.CreatedAt, DateTimeKind.Utc),
            row.CreatedBy), HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> AddAsync(SavePlumberRequest request, CancellationToken cancellationToken = default)
    {
        var plumber = new Plumber { Wallet = new LoyaltyWallet() };
        var phone = PhoneNumbers.Normalize(request.Phone);
        if (await CheckAsync(request, phone, plumber, cancellationToken) is { } failure)
            return failure;

        Apply(plumber, request, phone);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            context.Plumbers.Add(plumber);
            await context.SaveChangesAsync(cancellationToken);
            Record("Audit.PlumberCreated", plumber);
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Result<CreatedIdDto>.SuccessKey(Saved, new CreatedIdDto(plumber.Id), HttpStatusCode.Created);
        }
        catch (DbUpdateException ex) when (SqlErrors.IsUniqueViolation(ex))
        {
            await transaction.RollbackAsync(cancellationToken);
            if (await TakenAsync(phone, plumber.LicenseNumber, exceptId: 0, exceptUserId: null, cancellationToken) is { } taken)
                return taken;
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> UpdateAsync(int id, SavePlumberRequest request, CancellationToken cancellationToken = default)
    {
        var plumber = await context.Plumbers.Include(p => p.User).FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (plumber is null)
            return Result<CreatedIdDto>.FailureKey(NotFound, HttpStatusCode.NotFound);
        var phone = PhoneNumbers.Normalize(request.Phone);
        if (await CheckAsync(request, phone, plumber, cancellationToken) is { } failure)
            return failure;

        var before = await FieldsAsync(plumber, cancellationToken);
        Apply(plumber, request, phone);
        await PlumberAccountSync.ToAccountAsync(
            context, userManager, plumber, clock.GetUtcNow().UtcDateTime, currentUser.IpAddress, cancellationToken);

        var after = await FieldsAsync(plumber, cancellationToken);
        var changes = before.Zip(after, (old, now) => new AuditFieldChange(old.Field, old.Value, now.Value))
            .Where(change => change.Old != change.New)
            .ToList();
        if (changes.Count > 0)
            Record("Audit.PlumberUpdated", plumber, changes: changes);

        try
        {
            // One save, so one transaction: the plumber and their login change together.
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (SqlErrors.IsUniqueViolation(ex))
        {
            if (await TakenAsync(phone, plumber.LicenseNumber, id, plumber.UserId, cancellationToken) is { } taken)
                return taken;
            throw;
        }
        return Result<CreatedIdDto>.SuccessKey(Saved, new CreatedIdDto(id));
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> CreateAccountAsync(int id, CancellationToken cancellationToken = default)
    {
        var plumber = await context.Plumbers.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (plumber is null)
            return Result<CreatedIdDto>.FailureKey(NotFound, HttpStatusCode.NotFound);
        if (await AccountRefusalAsync(plumber, cancellationToken) is { } refusal)
            return Result<CreatedIdDto>.FailureKey(refusal, HttpStatusCode.Conflict, plumber.Name);

        var user = NewLogin(plumber);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            context.Users.Add(user);
            await context.SaveChangesAsync(cancellationToken);
            plumber.UserId = user.Id;
            Record("Audit.PlumberAccountCreated", plumber);
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Result<CreatedIdDto>.SuccessKey("Plumber.AccountCreated", new CreatedIdDto(id), HttpStatusCode.Created);
        }
        catch (DbUpdateException ex) when (SqlErrors.IsUniqueViolation(ex))
        {
            // Someone else took the number, or gave this plumber an account, since the check.
            await transaction.RollbackAsync(cancellationToken);
            var now = await context.Plumbers.AsNoTracking().FirstAsync(p => p.Id == id, cancellationToken);
            if (await AccountRefusalAsync(now, cancellationToken) is { } taken)
                return Result<CreatedIdDto>.FailureKey(taken, HttpStatusCode.Conflict, now.Name);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<PlumberAccountResultDto>>> CreateAccountsAsync(
        IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default)
    {
        try
        {
            return await TryCreateAccountsAsync(ids, cancellationToken);
        }
        catch (DbUpdateException ex) when (SqlErrors.IsUniqueViolation(ex))
        {
            // Someone took one of the numbers since the check. A second look refuses that one alone.
            context.ChangeTracker.Clear();
            return await TryCreateAccountsAsync(ids, cancellationToken);
        }
    }

    /// <summary>One attempt: everyone who can have a login gets it, or nobody does when a save fails.</summary>
    private async Task<Result<IReadOnlyList<PlumberAccountResultDto>>> TryCreateAccountsAsync(
        IReadOnlyCollection<int> ids, CancellationToken cancellationToken)
    {
        var picked = ids.Distinct().ToList();
        var plumbers = await context.Plumbers.Where(p => picked.Contains(p.Id)).ToDictionaryAsync(p => p.Id, cancellationToken);
        var used = await PhoneLogins.UsedAsync(context, plumbers.Values.Select(p => p.Phone).ToList(), cancellationToken);
        var results = picked.Select(id => plumbers.TryGetValue(id, out var plumber)
            ? AccountResult(plumber, AccountRefusal(plumber, used.Contains(plumber.Phone)))
            : new PlumberAccountResultDto(id, null, false, NotFound, localization.Resolve(NotFound))).ToList();

        var allowed = results.Where(r => r.Succeeded).Select(r => plumbers[r.Id]).ToList();
        if (allowed.Count == 0)
            return Result<IReadOnlyList<PlumberAccountResultDto>>.Success(results);

        // Hashing a password is slow on purpose: all of them before the first write, on every core, so
        // nothing in the database stays locked meanwhile.
        var users = allowed.AsParallel().AsOrdered().WithCancellation(cancellationToken).Select(NewLogin).ToList();
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        context.Users.AddRange(users);
        await context.SaveChangesAsync(cancellationToken);
        foreach (var (plumber, user) in allowed.Zip(users))
        {
            plumber.UserId = user.Id;
            Record("Audit.PlumberAccountCreated", plumber);
        }
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<IReadOnlyList<PlumberAccountResultDto>>.Success(results);
    }

    private PlumberAccountResultDto AccountResult(Plumber plumber, string? refusal)
        => new(plumber.Id, plumber.Name, refusal is null, refusal, refusal is null ? null : localization.Resolve(refusal, plumber.Name));

    /// <summary>The plumber's login, not added to the context.</summary>
    private ApplicationUser NewLogin(Plumber plumber) => PhoneLogins.New(
        userManager, UserType.Plumber, SeedPermissionCategory.Plumber, plumber.Name, plumber.Phone, plumber.CityId, plumber.Address);

    /// <inheritdoc />
    public Task<Result<CreatedIdDto>> DeactivateAsync(int id, DeactivatePlumberRequest request, CancellationToken cancellationToken = default)
        => SetActiveAsync(id, isActive: false, PartyQueries.Clean(request.Reason), cancellationToken);

    /// <inheritdoc />
    public Task<Result<CreatedIdDto>> ActivateAsync(int id, CancellationToken cancellationToken = default)
        => SetActiveAsync(id, isActive: true, reason: null, cancellationToken);

    /// <inheritdoc />
    public async Task<Result<PlumberPhoneOwnerDto?>> PhoneOwnerAsync(string? phone, int? exceptId, CancellationToken cancellationToken = default)
    {
        var number = PhoneNumbers.Normalize(phone);
        return Result<PlumberPhoneOwnerDto?>.Success(
            await context.Plumbers
                .AsNoTracking()
                .Where(p => p.Phone == number && p.Id != exceptId)
                .Select(p => new PlumberPhoneOwnerDto(p.Name, p.Id))
                .FirstOrDefaultAsync(cancellationToken),
            HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<FileDownload>> ExportAsync(PlumberExportQuery query, CancellationToken cancellationToken = default)
    {
        var filters = query.Filters();
        var keys = PartyQueries.Columns(query, PlumberExportColumns.All, out var unknown);
        if (unknown is not null)
            return Result<FileDownload>.FailureKey("Export.UnknownColumn", HttpStatusCode.BadRequest, unknown);

        var ids = PartyQueries.Ids(query);
        var plumbers = Filtered(filters);
        var rowsQuery = ids.Count > 0
            ? Rows(plumbers.Where(p => ids.Contains(p.Id)))
            : PartyQueries.PageOf(Rows(plumbers), query);
        // One row past the limit is enough for the export service to refuse (D45).
        var rows = await rowsQuery.Take(ExportLimits.MaxRows + 1).ToListAsync(cancellationToken);

        var table = new ExportTable(
            localization.Resolve("Plumbers.Title"),
            FileNamePrefix,
            keys.Select(key => new ExportColumn(
                Label(key), key == PlumberExportColumns.Points ? ExportColumnKind.Integer : ExportColumnKind.Text)).ToList(),
            rows.Select(row => (IReadOnlyList<object?>)keys.Select(key => Cell(row, key)).ToList()).ToList(),
            await ExportFiltersAsync(filters, cancellationToken));
        return await export.ExportAsync(table, query.Format, cancellationToken);
    }

    private object? Cell(Row row, string key) => key switch
    {
        PlumberExportColumns.Name => row.Name,
        PlumberExportColumns.Phone => row.Phone,
        PlumberExportColumns.Specialty => row.Specialty,
        PlumberExportColumns.LicenseNumber => row.LicenseNumber,
        PlumberExportColumns.Governorate => row.Governorate,
        PlumberExportColumns.City => row.City,
        PlumberExportColumns.Address => row.Address,
        PlumberExportColumns.Points => row.Points,
        PlumberExportColumns.HasAccount => AccountName(row.HasAccount),
        PlumberExportColumns.IsActive => ActiveName(row.IsActive),
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, "Unknown export column.")
    };

    private string Label(string key) => localization.Resolve($"Plumbers.Column.{key}");

    private string AccountName(bool hasAccount) => localization.Resolve(hasAccount ? "Plumbers.HasAccount" : "Plumbers.NoAccount");

    private string ActiveName(bool isActive) => localization.Resolve(isActive ? "UserStatus.Active" : "UserStatus.Suspended");

    /// <summary>The list's filters, shared with the export.</summary>
    private IQueryable<Plumber> Filtered(PlumberFilters filters)
    {
        var plumbers = context.Plumbers.AsNoTracking();
        if (PartyQueries.Clean(filters.Search) is { } term)
        {
            var digits = PhoneNumbers.SearchText(term);
            plumbers = digits is null
                ? plumbers.Where(p => p.Name.Contains(term))
                : plumbers.Where(p => p.Name.Contains(term) || p.Phone.Contains(digits));
        }
        if (filters.GovernorateId is { } governorateId)
            plumbers = plumbers.Where(p => p.City != null && p.City.GovernrateId == governorateId);
        if (filters.CityId is { } cityId)
            plumbers = plumbers.Where(p => p.CityId == cityId);
        if (filters.HasAccount is { } hasAccount)
            plumbers = plumbers.Where(p => (p.UserId != null) == hasAccount);
        if (filters.IsActive is { } isActive)
            plumbers = plumbers.Where(p => p.IsActive == isActive);
        return plumbers;
    }

    /// <summary>The rows by name, projected in SQL.</summary>
    private IQueryable<Row> Rows(IQueryable<Plumber> plumbers)
    {
        var en = LocalizedNames.IsEnglish(localization.CurrentLanguage);
        return plumbers
            .OrderBy(p => p.Name)
            .ThenBy(p => p.Id)
            .Select(p => new Row
            {
                Id = p.Id,
                Name = p.Name,
                Phone = p.Phone,
                Specialty = p.Specialty,
                LicenseNumber = p.LicenseNumber,
                Governorate = p.City == null ? null : en ? p.City.Governrate.NameEn ?? p.City.Governrate.NameAr : p.City.Governrate.NameAr,
                City = p.City == null ? null : en ? p.City.NameEn ?? p.City.NameAr : p.City.NameAr,
                Address = p.Address,
                Points = p.Wallet.Points,
                HasAccount = p.UserId != null,
                IsActive = p.IsActive
            });
    }

    /// <summary>The first thing wrong with the request, or null. <paramref name="current"/> is the saved plumber, or an empty one.</summary>
    private async Task<Result<CreatedIdDto>?> CheckAsync(
        SavePlumberRequest request, string phone, Plumber current, CancellationToken cancellationToken)
    {
        if (!PhoneNumbers.IsMobile(phone))
            return Result<CreatedIdDto>.FailureKey("Party.InvalidPhone", HttpStatusCode.BadRequest);
        if (!await PartyQueries.IsCityAllowedAsync(context, request.CityId, current.CityId, cancellationToken))
            return Result<CreatedIdDto>.ValidationFailure(
                new Dictionary<string, string[]> { ["cityId"] = ["Common.InvalidValue"] });
        return await TakenAsync(phone, PartyQueries.Clean(request.LicenseNumber), current.Id, current.UserId, cancellationToken);
    }

    /// <summary>409 when another plumber has the phone or the licence, or another account has the phone of a plumber with a login.</summary>
    private async Task<Result<CreatedIdDto>?> TakenAsync(
        string phone, string? licenseNumber, int exceptId, string? exceptUserId, CancellationToken cancellationToken)
    {
        var others = context.Plumbers.AsNoTracking().Where(p => p.Id != exceptId);
        if (await others.Where(p => p.Phone == phone).Select(p => p.Name).FirstOrDefaultAsync(cancellationToken) is { } phoneOwner)
            return Result<CreatedIdDto>.FailureKey("Plumber.PhoneTaken", HttpStatusCode.Conflict, phoneOwner);
        if (licenseNumber is not null
            && await others.Where(p => p.LicenseNumber == licenseNumber).Select(p => p.Name).FirstOrDefaultAsync(cancellationToken) is { } licenseOwner)
            return Result<CreatedIdDto>.FailureKey("Plumber.LicenseTaken", HttpStatusCode.Conflict, licenseOwner);
        if (exceptUserId is not null && await PhoneLogins.Owners(context, phone, exceptUserId).AnyAsync(cancellationToken))
            return Result<CreatedIdDto>.FailureKey("Party.PhoneInUse", HttpStatusCode.Conflict);
        return null;
    }

    /// <summary>Why the plumber can't get a login now, as a message key (its text may take the name), or null.</summary>
    private async Task<string?> AccountRefusalAsync(Plumber plumber, CancellationToken cancellationToken)
        => AccountRefusal(plumber, phoneIsUsed: false)
           ?? AccountRefusal(plumber, await PhoneLogins.Owners(context, plumber.Phone, exceptUserId: null).AnyAsync(cancellationToken));

    /// <summary>The rule itself, the same for one plumber and for many.</summary>
    internal static string? AccountRefusal(Plumber plumber, bool phoneIsUsed) => plumber switch
    {
        { UserId: not null } => HasAccount,
        { IsActive: false } => Inactive,
        _ => phoneIsUsed ? PhoneHasAccount : null
    };

    private static void Apply(Plumber plumber, SavePlumberRequest request, string phone)
    {
        plumber.Name = request.Name.Trim();
        plumber.Phone = phone;
        plumber.CityId = request.CityId;
        plumber.Address = PartyQueries.Clean(request.Address);
        plumber.Specialty = PartyQueries.Clean(request.Specialty);
        plumber.LicenseNumber = PartyQueries.Clean(request.LicenseNumber);
    }

    /// <summary>
    /// With a login, the users screen's own code changes it and <see cref="PlumberAccountSync"/> carries the
    /// status here, so both screens always agree.
    /// </summary>
    private async Task<Result<CreatedIdDto>> SetActiveAsync(int id, bool isActive, string? reason, CancellationToken cancellationToken)
    {
        var plumber = await context.Plumbers.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (plumber is null)
            return Result<CreatedIdDto>.FailureKey(NotFound, HttpStatusCode.NotFound);
        if (plumber.IsActive == isActive)
            return Result<CreatedIdDto>.FailureKey(isActive ? "Plumber.AlreadyActive" : "Plumber.AlreadyInactive", HttpStatusCode.Conflict);

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (plumber.UserId is { } userId)
        {
            var changed = isActive
                ? await userAdmin.ReactivateAsync(userId, cancellationToken)
                : await userAdmin.SuspendAsync(userId, new SuspendUserRequest { reason = reason ?? string.Empty }, cancellationToken);
            if (!changed.IsSuccess)
                return Result<CreatedIdDto>.FailureFrom(changed);
        }
        else
        {
            plumber.IsActive = isActive;
        }

        Record(isActive ? "Audit.PlumberReactivated" : "Audit.PlumberSuspended", plumber, reason);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey(isActive ? "Plumber.Activated" : "Plumber.Deactivated", new CreatedIdDto(id));
    }

    private void Record(string eventKey, Plumber plumber, string? note = null, IReadOnlyList<AuditFieldChange>? changes = null)
        => auditTrail.Record(new AuditEvent(
            AuditAreas.Plumbers, eventKey, nameof(Plumber), plumber.Id.ToString(CultureInfo.InvariantCulture), plumber.Name, note, changes));

    /// <summary>What the change log compares, always in the same order.</summary>
    private async Task<IReadOnlyList<(string Field, string? Value)>> FieldsAsync(Plumber plumber, CancellationToken cancellationToken)
    {
        var city = plumber.CityId is { } cityId
            ? await context.City.Where(c => c.Id == cityId).Select(c => c.NameAr).FirstOrDefaultAsync(cancellationToken)
            : null;
        return
        [
            (nameof(Plumber.Name), plumber.Name),
            (nameof(Plumber.Phone), plumber.Phone),
            (nameof(Plumber.City), city),
            (nameof(Plumber.Address), plumber.Address),
            (nameof(Plumber.Specialty), plumber.Specialty),
            (nameof(Plumber.LicenseNumber), plumber.LicenseNumber)
        ];
    }

    /// <summary>The filters printed above the table.</summary>
    private async Task<IReadOnlyList<ExportFilter>> ExportFiltersAsync(PlumberFilters filters, CancellationToken cancellationToken)
    {
        var list = new List<ExportFilter>();
        if (PartyQueries.Clean(filters.Search) is { } search)
            list.Add(new ExportFilter(localization.Resolve("Parties.Filter.Search"), search));
        list.AddRange(await PartyQueries.RegionFiltersAsync(context, localization, filters.GovernorateId, filters.CityId, cancellationToken));
        if (filters.HasAccount is { } hasAccount)
            list.Add(new ExportFilter(Label(PlumberExportColumns.HasAccount), AccountName(hasAccount)));
        if (filters.IsActive is { } isActive)
            list.Add(new ExportFilter(Label(PlumberExportColumns.IsActive), ActiveName(isActive)));
        return list;
    }

    /// <summary>A plumber as the list and the export read it.</summary>
    private sealed class Row
    {
        public required int Id { get; init; }
        public required string Name { get; init; }
        public required string Phone { get; init; }
        public string? Specialty { get; init; }
        public string? LicenseNumber { get; init; }
        public string? Governorate { get; init; }
        public string? City { get; init; }
        public string? Address { get; init; }
        public required int Points { get; init; }
        public required bool HasAccount { get; init; }
        public required bool IsActive { get; init; }
    }
}
