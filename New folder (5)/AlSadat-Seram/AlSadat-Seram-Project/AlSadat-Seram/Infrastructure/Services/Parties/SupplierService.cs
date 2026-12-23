using Application.Common;
using Application.CommonPagination;
using Application.DTOs.Authorization;
using Application.DTOs.Export;
using Application.DTOs.Files;
using Application.DTOs.FinanceDtos;
using Application.DTOs.Parties;
using Application.DTOs.Purchases;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Export;
using Application.Services.contract.Finance;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Parties;
using Application.Services.contract.Purchases;
using Domain.Common;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Infrastructure.Services.Parties;

/// <inheritdoc cref="ISupplierService" />
public sealed class SupplierService(
    AppDbContext context,
    IAccountService accounts,
    IExportService export,
    ISupplierPurchasesService purchases,
    ICurrentUserService currentUser,
    ILocalizationService localization) : ISupplierService
{
    private const string NotFound = "Supplier.NotFound";
    private const string Saved = "Supplier.Saved";
    private const string FileNamePrefix = "suppliers";
    private const string NameSeparator = "، ";

    private bool CanSeeBalance => currentUser.HasPermission(PurchasesPermissions.SuppliersViewBalance);

    private bool CanSeePurchases => currentUser.HasPermission(PurchasesPermissions.InvoicesView);

    /// <inheritdoc />
    public async Task<Result<SupplierListDto>> ListAsync(SupplierListQuery query, CancellationToken cancellationToken = default)
    {
        var filters = query.Filters();
        if (filters.Balance is not null && !CanSeeBalance)
            return Result<SupplierListDto>.FailureKey(ErrorCodes.PermissionDenied, HttpStatusCode.Forbidden);

        var page = await Rows(Filtered(filters))
            .ToPagedResultAsync(query, cancellationToken);
        var bought = CanSeePurchases ? await purchases.RowsAsync(page.Items.Select(r => r.Id).ToList(), cancellationToken) : null;
        var items = page.Items
            .Select(r =>
            {
                var row = bought is null ? null : bought.GetValueOrDefault(r.Id, SupplierPurchasesRowDto.Empty);
                return new SupplierListItemDto(r.Id, r.Name, r.Phone, r.City, r.Balance, r.IsActive, row?.Supplies, row?.LastInvoiceAt);
            })
            .ToList();
        var summary = new SupplierSummaryDto(
            await context.Suppliers.CountAsync(cancellationToken),
            CanSeeBalance ? await TotalPayableAsync(cancellationToken) : null);
        return Result<SupplierListDto>.Success(new SupplierListDto(
            new PagedResult<SupplierListItemDto>(items, page.TotalCount, page.Page, page.PageSize), summary), HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<SupplierLookupDto>>> LookupAsync(SupplierLookupQuery query, CancellationToken cancellationToken = default)
    {
        var includeId = query.IncludeId;
        var suppliers = Filtered(new SupplierFilters(
            query.Search, null, null, query.Purpose == SupplierLookupPurpose.Purchase ? true : null, null));
        var rows = await Rows(suppliers)
            .Take(SupplierLookupQuery.MaxItems)
            .Select(r => new SupplierLookupDto(r.Id, r.Name, r.Phone, r.Balance))
            .ToListAsync(cancellationToken);
        // The held one may be inactive, past the limit, or not match the search.
        if (includeId is not null && rows.TrueForAll(r => r.Id != includeId))
            rows.InsertRange(0, await Rows(context.Suppliers.AsNoTracking().Where(s => s.Id == includeId))
                .Select(r => new SupplierLookupDto(r.Id, r.Name, r.Phone, r.Balance))
                .ToListAsync(cancellationToken));
        return Result<IReadOnlyList<SupplierLookupDto>>.Success(rows);
    }

    /// <inheritdoc />
    public async Task<Result<SupplierDetailsDto>> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var showBalance = CanSeeBalance;
        var en = LocalizedNames.IsEnglish(localization.CurrentLanguage);
        var supplier = await context.Suppliers
            .AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new SupplierDetailsDto(
                s.Id,
                s.Name,
                s.Phone,
                s.City == null ? (int?)null : s.City.GovernrateId,
                s.City == null ? null : en ? s.City.Governrate.NameEn ?? s.City.Governrate.NameAr : s.City.Governrate.NameAr,
                s.CityId,
                s.City == null ? null : en ? s.City.NameEn ?? s.City.NameAr : s.City.NameAr,
                s.Address,
                !showBalance
                    ? null
                    : context.journalEntriesDetails
                        .Where(d => d.AccountId == s.AccountId && d.JournalEntry.Status == JournalEntryStatus.Posted)
                        .Sum(d => (decimal?)(d.Credit - d.Debit)) ?? 0m,
                s.IsActive,
                DateTime.SpecifyKind(s.CreatedAt, DateTimeKind.Utc),
                context.Users.Where(u => u.Id == s.CreatedBy).Select(u => u.FullName).FirstOrDefault()))
            .FirstOrDefaultAsync(cancellationToken);
        return supplier is null
            ? Result<SupplierDetailsDto>.FailureKey(NotFound, HttpStatusCode.NotFound)
            : Result<SupplierDetailsDto>.Success(supplier, HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> AddAsync(SaveSupplierRequest request, CancellationToken cancellationToken = default)
    {
        var phone = PhoneNumbers.Normalize(request.Phone);
        if (await CheckAsync(request, phone, existing: null, cancellationToken) is { } failure)
            return failure;

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var supplier = new Supplier
            {
                AccountId = await accounts.CreatePartyAccountAsync(PartyAccountParent.Suppliers, request.Name.Trim(), nameEn: null, cancellationToken)
            };
            Apply(supplier, request, phone);
            context.Suppliers.Add(supplier);
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Result<CreatedIdDto>.SuccessKey(Saved, new CreatedIdDto(supplier.Id), HttpStatusCode.Created);
        }
        catch (DbUpdateException ex) when (SqlErrors.IsUniqueViolation(ex))
        {
            await transaction.RollbackAsync(cancellationToken);
            if (await PhoneFailureAsync(phone, exceptId: null, cancellationToken) is { } taken)
                return taken;
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> UpdateAsync(int id, SaveSupplierRequest request, CancellationToken cancellationToken = default)
    {
        var supplier = await context.Suppliers.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (supplier is null)
            return Result<CreatedIdDto>.FailureKey(NotFound, HttpStatusCode.NotFound);

        var phone = PhoneNumbers.Normalize(request.Phone);
        if (await CheckAsync(request, phone, supplier, cancellationToken) is { } failure)
            return failure;

        var oldName = supplier.Name;
        Apply(supplier, request, phone);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            if (supplier.Name != oldName)
                await accounts.RenamePartyAccountAsync(supplier.AccountId, supplier.Name, nameEn: null, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (SqlErrors.IsUniqueViolation(ex))
        {
            await transaction.RollbackAsync(cancellationToken);
            if (await PhoneFailureAsync(phone, id, cancellationToken) is { } taken)
                return taken;
            throw;
        }
        return Result<CreatedIdDto>.SuccessKey(Saved, new CreatedIdDto(id));
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> SetActiveAsync(int id, bool isActive, CancellationToken cancellationToken = default)
    {
        var supplier = await context.Suppliers.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (supplier is null)
            return Result<CreatedIdDto>.FailureKey(NotFound, HttpStatusCode.NotFound);
        if (supplier.IsActive == isActive)
            return Result<CreatedIdDto>.FailureKey(isActive ? "Supplier.AlreadyActive" : "Supplier.AlreadyInactive", HttpStatusCode.Conflict);

        supplier.IsActive = isActive;
        await context.SaveChangesAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey(isActive ? "Supplier.Activated" : "Supplier.Deactivated", new CreatedIdDto(id));
    }

    /// <inheritdoc />
    public async Task<Result<SupplierPhoneOwnerDto?>> PhoneOwnerAsync(string? phone, int? exceptId, CancellationToken cancellationToken = default)
        => Result<SupplierPhoneOwnerDto?>.Success(
            await FindOwnerAsync(PhoneNumbers.Normalize(phone), exceptId, cancellationToken), HttpStatusCode.OK);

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
    public async Task<Result<FileDownload>> ExportAsync(SupplierExportQuery query, CancellationToken cancellationToken = default)
    {
        var filters = query.Filters();
        if (filters.Balance is not null && !CanSeeBalance)
            return Result<FileDownload>.FailureKey(ErrorCodes.PermissionDenied, HttpStatusCode.Forbidden);
        var keys = PartyQueries.Columns(query, SupplierExportColumns.All, out var unknown);
        if (unknown is not null)
            return Result<FileDownload>.FailureKey("Export.UnknownColumn", HttpStatusCode.BadRequest, unknown);
        if (!CanSeeBalance)
            keys.Remove(SupplierExportColumns.Balance);
        if (!CanSeePurchases)
            keys.RemoveAll(key => key is SupplierExportColumns.Supplies or SupplierExportColumns.LastInvoice);

        var ids = PartyQueries.Ids(query);
        var suppliers = Filtered(filters);
        var rowsQuery = ids.Count > 0
            ? Rows(suppliers.Where(s => ids.Contains(s.Id)))
            : PartyQueries.PageOf(Rows(suppliers), query);
        // One row past the limit is enough for the export service to refuse (D45).
        var rows = await rowsQuery.Take(ExportLimits.MaxRows + 1).ToListAsync(cancellationToken);
        var bought = keys.Exists(key => key is SupplierExportColumns.Supplies or SupplierExportColumns.LastInvoice)
            ? await purchases.RowsAsync(rows.ConvertAll(r => r.Id), cancellationToken)
            : new Dictionary<int, SupplierPurchasesRowDto>();

        var table = new ExportTable(
            localization.Resolve("Suppliers.Title"),
            FileNamePrefix,
            keys.Select(key => new ExportColumn(
                localization.Resolve($"Suppliers.Column.{key}"),
                KindOf(key))).ToList(),
            rows.Select(row => (IReadOnlyList<object?>)keys
                .Select(key => Cell(row, bought.GetValueOrDefault(row.Id, SupplierPurchasesRowDto.Empty), key)).ToList()).ToList(),
            await ExportFiltersAsync(filters, cancellationToken));
        return await export.ExportAsync(table, query.Format, cancellationToken);
    }

    private static ExportColumnKind KindOf(string key) => key switch
    {
        SupplierExportColumns.Balance => ExportColumnKind.Money,
        SupplierExportColumns.LastInvoice => ExportColumnKind.Date,
        _ => ExportColumnKind.Text
    };

    private object? Cell(Row row, SupplierPurchasesRowDto bought, string key) => key switch
    {
        SupplierExportColumns.Name => row.Name,
        SupplierExportColumns.Phone => row.Phone,
        SupplierExportColumns.Governorate => row.Governorate,
        SupplierExportColumns.City => row.City,
        SupplierExportColumns.Address => row.Address,
        SupplierExportColumns.Supplies => string.Join(NameSeparator, bought.Supplies),
        SupplierExportColumns.Balance => row.Balance,
        SupplierExportColumns.LastInvoice => bought.LastInvoiceAt,
        SupplierExportColumns.IsActive => ActiveName(row.IsActive),
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, "Unknown export column.")
    };

    private string ActiveName(bool isActive) => localization.Resolve(isActive ? "UserStatus.Active" : "UserStatus.Suspended");

    /// <summary>The list's filters, shared with the export.</summary>
    private IQueryable<Supplier> Filtered(SupplierFilters filters)
    {
        var suppliers = context.Suppliers.AsNoTracking();
        if (PartyQueries.Clean(filters.Search) is { } term)
        {
            var digits = PhoneNumbers.SearchText(term);
            suppliers = digits is null
                ? suppliers.Where(s => s.Name.Contains(term))
                : suppliers.Where(s => s.Name.Contains(term) || s.Phone.Contains(digits));
        }
        if (filters.GovernorateId is { } governorateId)
            suppliers = suppliers.Where(s => s.City != null && s.City.GovernrateId == governorateId);
        if (filters.CityId is { } cityId)
            suppliers = suppliers.Where(s => s.CityId == cityId);
        if (filters.IsActive is { } isActive)
            suppliers = suppliers.Where(s => s.IsActive == isActive);

        if (filters.Balance is { } balance)
        {
            var withBalance = suppliers.Select(s => new
            {
                Supplier = s,
                Balance = context.journalEntriesDetails
                    .Where(d => d.AccountId == s.AccountId && d.JournalEntry.Status == JournalEntryStatus.Posted)
                    .Sum(d => (decimal?)(d.Credit - d.Debit)) ?? 0m
            });
            suppliers = (balance switch
            {
                SupplierBalanceFilter.Payable => withBalance.Where(x => x.Balance > 0),
                SupplierBalanceFilter.Receivable => withBalance.Where(x => x.Balance < 0),
                _ => withBalance.Where(x => x.Balance == 0)
            }).Select(x => x.Supplier);
        }
        return suppliers;
    }

    /// <summary>The rows by name, projected in SQL; one query for the page, balances included.</summary>
    private IQueryable<Row> Rows(IQueryable<Supplier> suppliers)
    {
        var showBalance = CanSeeBalance;
        var en = LocalizedNames.IsEnglish(localization.CurrentLanguage);
        return suppliers
            .OrderBy(s => s.Name)
            .ThenBy(s => s.Id)
            .Select(s => new Row
            {
                Id = s.Id,
                Name = s.Name,
                Phone = s.Phone,
                Governorate = s.City == null ? null : en ? s.City.Governrate.NameEn ?? s.City.Governrate.NameAr : s.City.Governrate.NameAr,
                City = s.City == null ? null : en ? s.City.NameEn ?? s.City.NameAr : s.City.NameAr,
                Address = s.Address,
                IsActive = s.IsActive,
                Balance = !showBalance
                    ? null
                    : context.journalEntriesDetails
                        .Where(d => d.AccountId == s.AccountId && d.JournalEntry.Status == JournalEntryStatus.Posted)
                        .Sum(d => (decimal?)(d.Credit - d.Debit)) ?? 0m
            });
    }

    /// <summary>What we owe the suppliers we owe; one who owes us isn't subtracted.</summary>
    private async Task<decimal> TotalPayableAsync(CancellationToken cancellationToken)
        => await context.journalEntriesDetails
            .Where(d => d.JournalEntry.Status == JournalEntryStatus.Posted && context.Suppliers.Any(s => s.AccountId == d.AccountId))
            .GroupBy(d => d.AccountId)
            .Select(g => g.Sum(d => d.Credit - d.Debit))
            .Where(balance => balance > 0)
            .SumAsync(cancellationToken);

    /// <summary>The first thing wrong with the request, or null.</summary>
    private async Task<Result<CreatedIdDto>?> CheckAsync(
        SaveSupplierRequest request, string phone, Supplier? existing, CancellationToken cancellationToken)
    {
        if (!PhoneNumbers.IsMobileOrLandline(phone))
            return Result<CreatedIdDto>.FailureKey("Party.InvalidSupplierPhone", HttpStatusCode.BadRequest);
        if (!await PartyQueries.IsCityAllowedAsync(context, request.CityId, existing?.CityId, cancellationToken))
            return Result<CreatedIdDto>.ValidationFailure(
                new Dictionary<string, string[]> { ["cityId"] = ["Common.InvalidValue"] });
        return await PhoneFailureAsync(phone, existing?.Id, cancellationToken);
    }

    private async Task<Result<CreatedIdDto>?> PhoneFailureAsync(string phone, int? exceptId, CancellationToken cancellationToken)
        => await FindOwnerAsync(phone, exceptId, cancellationToken) is { } owner
            ? Result<CreatedIdDto>.FailureKey("Supplier.PhoneTaken", HttpStatusCode.Conflict, owner.Name)
            : null;

    private Task<SupplierPhoneOwnerDto?> FindOwnerAsync(string phone, int? exceptId, CancellationToken cancellationToken)
        => context.Suppliers
            .AsNoTracking()
            .Where(s => s.Phone == phone && s.Id != exceptId)
            .Select(s => new SupplierPhoneOwnerDto(s.Name, s.Id))
            .FirstOrDefaultAsync(cancellationToken);

    private static void Apply(Supplier supplier, SaveSupplierRequest request, string phone)
    {
        supplier.Name = request.Name.Trim();
        supplier.Phone = phone;
        supplier.CityId = request.CityId;
        supplier.Address = PartyQueries.Clean(request.Address);
    }

    private Task<int?> AccountIdAsync(int id, CancellationToken cancellationToken)
        => context.Suppliers.Where(s => s.Id == id).Select(s => (int?)s.AccountId).FirstOrDefaultAsync(cancellationToken);

    /// <summary>The filters printed above the table.</summary>
    private async Task<IReadOnlyList<ExportFilter>> ExportFiltersAsync(SupplierFilters filters, CancellationToken cancellationToken)
    {
        var list = new List<ExportFilter>();
        if (PartyQueries.Clean(filters.Search) is { } search)
            list.Add(new ExportFilter(localization.Resolve("Parties.Filter.Search"), search));
        list.AddRange(await PartyQueries.RegionFiltersAsync(context, localization, filters.GovernorateId, filters.CityId, cancellationToken));
        if (filters.IsActive is { } isActive)
            list.Add(new ExportFilter(Label(SupplierExportColumns.IsActive), ActiveName(isActive)));
        if (filters.Balance is { } balance)
            list.Add(new ExportFilter(Label(SupplierExportColumns.Balance), localization.Resolve($"Suppliers.Balance.{balance}")));
        return list;

        string Label(string key) => localization.Resolve($"Suppliers.Column.{key}");
    }

    /// <summary>A supplier as the list and the export read it.</summary>
    private sealed class Row
    {
        public required int Id { get; init; }
        public required string Name { get; init; }
        public required string Phone { get; init; }
        public string? Governorate { get; init; }
        public string? City { get; init; }
        public string? Address { get; init; }
        public decimal? Balance { get; init; }
        public required bool IsActive { get; init; }
    }
}
