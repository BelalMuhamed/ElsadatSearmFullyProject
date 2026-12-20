using Application.Common;
using Application.CommonPagination;
using Application.DTOs.Audit;
using Application.DTOs.Export;
using Application.DTOs.Files;
using Application.DTOs.FinanceDtos;
using Application.DTOs.FinanceDtos.Posting;
using Application.Services.contract.AuditTrail;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Export;
using Application.Services.contract.Finance;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Domain.Entities.Finance;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Printing;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Net;

namespace Infrastructure.Services.FinanceService;

/// <summary>
/// Manual journal entries (contract M3 §1.4, §2.3). Drafts are written here; posting and reversing
/// go through <see cref="IJournalPostingService"/> inside this service's transaction (M3 §1.6).
/// </summary>
public sealed class JournalEntryService(
    AppDbContext context,
    IJournalPostingService posting,
    ICurrentUserService currentUser,
    ILocalizationService localization,
    IAuditTrail auditTrail,
    IExportService export,
    TimeProvider timeProvider) : IJournalEntryService
{
    private const string DraftSaved = "Journal.DraftSaved";
    private const string Posted = "Journal.Posted";
    private const string DraftDeleted = "Journal.DraftDeleted";
    private const string Reversed = "Journal.Reversed";
    private const string ReversedEvent = "Audit.JournalReversed";
    private const string ReversedByField = "ReversedBy";
    private const string FileNamePrefix = "journal-entries";
    private const string DateFormat = "yyyy-MM-dd";

    /// <inheritdoc />
    public async Task<Result<PagedResult<JournalEntryListItemDto>>> ListAsync(JournalEntryFilters filters, CancellationToken cancellationToken = default)
    {
        if (filters.From is { } from && filters.To is { } to && to < from)
            return Result<PagedResult<JournalEntryListItemDto>>.FailureKey(ErrorCodes.InvalidDateRange);

        var page = await Filtered(filters)
            .OrderByDescending(e => e.EntryDate)
            .ThenByDescending(e => e.Id)
            .Select(e => new EntryRow
            {
                Id = e.Id,
                EntryNumber = e.EntryNumber,
                EntryDate = e.EntryDate,
                Status = e.Status,
                SourceType = e.SourceType,
                SourceId = e.SourceId,
                ManualType = e.ManualType,
                Description = e.Desc,
                ReferenceNo = e.ReferenceNo,
                TotalDebit = e.Details.Sum(d => (decimal?)d.Debit) ?? 0m,
                TotalCredit = e.Details.Sum(d => (decimal?)d.Credit) ?? 0m,
                CreatedByName = context.Users.Where(u => u.Id == e.CreatedBy).Select(u => u.FullName).FirstOrDefault(),
                PostedByName = context.Users.Where(u => u.Id == e.PostedBy).Select(u => u.FullName).FirstOrDefault(),
                PostedAt = e.PostedAt,
                ReversedBy = context.journalEntries
                    .Where(r => r.ReversalOfEntryId == e.Id)
                    .Select(r => new JournalEntryRefDto(r.Id, r.EntryNumber))
                    .FirstOrDefault(),
                ReversalOf = e.ReversalOf == null ? null : new JournalEntryRefDto(e.ReversalOf.Id, e.ReversalOf.EntryNumber)
            })
            .ToPagedResultAsync(filters, cancellationToken);

        var items = page.Items.Select(r => new JournalEntryListItemDto(
            r.Id, r.EntryNumber, DateOnly.FromDateTime(r.EntryDate), r.Status.ToString(),
            r.SourceType?.ToString(), SourceName(r.SourceType),
            r.ManualType?.ToString(), r.ManualType is { } type ? localization.Resolve($"Journal.ManualType.{type}") : null,
            r.Description, r.ReferenceNo, r.TotalDebit, r.TotalDebit == r.TotalCredit,
            r.CreatedByName, r.PostedByName, Utc(r.PostedAt), r.ReversedBy, r.ReversalOf,
            DocumentLink(r.SourceType, r.SourceId))).ToList();
        return Result<PagedResult<JournalEntryListItemDto>>.Success(
            new PagedResult<JournalEntryListItemDto>(items, page.TotalCount, page.Page, page.PageSize));
    }

    /// <inheritdoc />
    public async Task<Result<FileDownload>> ExportAsync(JournalEntryExportQuery query, CancellationToken cancellationToken = default)
    {
        if (query.From is { } from && query.To is { } to && to < from)
            return Result<FileDownload>.FailureKey(ErrorCodes.InvalidDateRange);
        if (!Enum.IsDefined(query.Layout))
            return Result<FileDownload>.FailureKey("Common.InvalidValue");

        var keys = (query.Columns ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (keys.Count == 0)
            keys = [.. JournalExportColumns.All];
        if (keys.FirstOrDefault(k => !JournalExportColumns.All.Contains(k)) is { } unknown)
            return Result<FileDownload>.FailureKey("Export.UnknownColumn", HttpStatusCode.BadRequest, unknown);

        var byLine = query.Layout == JournalExportLayout.Lines;
        if (byLine)
            keys = [.. keys.Where(k => k != JournalExportColumns.Total), .. JournalExportColumns.LineColumns];

        var entries = Filtered(query).OrderByDescending(e => e.EntryDate).ThenByDescending(e => e.Id);
        IQueryable<JournalEntries> chosen = entries;
        if (query.Page is { } pageNumber)
        {
            var page = new PageRequest { Page = pageNumber, PageSize = query.PageSize ?? PageRequest.DefaultPageSize };
            chosen = entries.Skip((page.Page - 1) * page.PageSize).Take(page.PageSize);
        }

        var rows = byLine
            ? await LineRows(chosen).Take(ExportLimits.MaxRows + 1).ToListAsync(cancellationToken)
            : await chosen.Take(ExportLimits.MaxRows + 1).Select(e => new ExportRow
            {
                EntryNumber = e.EntryNumber,
                EntryDate = e.EntryDate,
                Status = e.Status,
                SourceType = e.SourceType,
                Description = e.Desc,
                ReferenceNo = e.ReferenceNo,
                Total = e.Details.Sum(d => (decimal?)d.Debit) ?? 0m,
                CreatedByName = context.Users.Where(u => u.Id == e.CreatedBy).Select(u => u.FullName).FirstOrDefault()
            }).ToListAsync(cancellationToken);

        var language = localization.CurrentLanguage;
        var table = new ExportTable(
            localization.Resolve(byLine ? "Journal.LinesTitle" : "Journal.ListTitle"),
            FileNamePrefix,
            keys.Select(Column).ToList(),
            rows.Select(row => (IReadOnlyList<object?>)keys.Select(key => Cell(row, key, language)).ToList()).ToList(),
            await ExportFiltersAsync(query, cancellationToken));
        return await export.ExportAsync(table, query.Format, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<JournalEntryDetailDto>> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var language = localization.CurrentLanguage;
        var entry = await context.journalEntries.AsNoTracking()
            .Where(e => e.Id == id)
            .Select(e => new
            {
                e.Id,
                e.EntryNumber,
                e.EntryDate,
                e.Status,
                e.SourceType,
                e.SourceId,
                e.ManualType,
                e.ReferenceNo,
                e.Desc,
                e.IsSystemGenerated,
                e.CreatedAt,
                e.PostedAt,
                e.RowVersion,
                CreatedByName = context.Users.Where(u => u.Id == e.CreatedBy).Select(u => u.FullName).FirstOrDefault(),
                PostedByName = context.Users.Where(u => u.Id == e.PostedBy).Select(u => u.FullName).FirstOrDefault(),
                ReversedBy = context.journalEntries
                    .Where(r => r.ReversalOfEntryId == e.Id)
                    .Select(r => new JournalEntryRefDto(r.Id, r.EntryNumber))
                    .FirstOrDefault(),
                ReversalOf = e.ReversalOf == null ? null : new JournalEntryRefDto(e.ReversalOf.Id, e.ReversalOf.EntryNumber),
                Lines = e.Details.OrderBy(d => d.Id).Select(d => new
                {
                    d.Id,
                    d.AccountId,
                    d.Account.AccountCode,
                    d.Account.NameAr,
                    d.Account.NameEn,
                    d.Description,
                    d.Debit,
                    d.Credit
                }).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (entry is null)
            return Result<JournalEntryDetailDto>.FailureKey(JournalErrorCodes.EntryNotFound, HttpStatusCode.NotFound);

        var amounts = entry.Lines.Select(l => new JournalAmounts(l.Debit, l.Credit)).ToList();
        var isDraft = entry.Status == JournalEntryStatus.Draft;
        var postReason = isDraft ? PostBlockedReason(amounts) : null;
        var reverseReason = ReverseBlockedReason(
            ManualJournalRules.ReverseBlocker(
                entry.Status, ManualJournalRules.IsReversedFromDocument(entry.IsSystemGenerated, entry.SourceType),
                entry.ReversalOf is not null, entry.ReversedBy is not null),
            entry.ReversedBy);

        return Result<JournalEntryDetailDto>.Success(new JournalEntryDetailDto(
            entry.Id,
            entry.EntryNumber,
            DateOnly.FromDateTime(entry.EntryDate),
            entry.Status.ToString(),
            entry.SourceType?.ToString(),
            entry.ManualType?.ToString(),
            entry.ReferenceNo,
            entry.Desc,
            entry.Lines.Select(l => new JournalEntryLineDto(
                l.Id, l.AccountId, l.AccountCode, LocalizedNames.Pick(l.NameAr, l.NameEn, language), l.Description, l.Debit, l.Credit)).ToList(),
            amounts.Sum(a => a.Debit),
            amounts.Sum(a => a.Credit),
            ManualJournalRules.Difference(amounts),
            isDraft && currentUser.HasPermission(AccountingPermissions.JournalEntriesCreate),
            isDraft && postReason is null,
            postReason,
            reverseReason is null,
            reverseReason,
            entry.ReversedBy,
            entry.ReversalOf,
            DocumentLink(entry.SourceType, entry.SourceId),
            entry.CreatedByName,
            DateTime.SpecifyKind(entry.CreatedAt, DateTimeKind.Utc),
            entry.PostedByName,
            Utc(entry.PostedAt),
            RowVersions.ToText(entry.RowVersion)));
    }

    /// <inheritdoc />
    public async Task<Result<SavedJournalEntryDto>> CreateAsync(SaveJournalEntryRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Post && !currentUser.HasPermission(AccountingPermissions.JournalEntriesPost))
            return Result<SavedJournalEntryDto>.FailureKey(ErrorCodes.PermissionDenied, HttpStatusCode.Forbidden);
        if (await ValidateAsync(request, cancellationToken) is { } errors)
            return Result<SavedJournalEntryDto>.ValidationFailure(errors);

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var entry = new JournalEntries
        {
            Status = JournalEntryStatus.Draft,
            SourceType = JournalSourceType.Manual,
            IsSystemGenerated = false
        };
        Apply(entry, request);
        context.journalEntries.Add(entry);
        await context.SaveChangesAsync(cancellationToken);

        var result = await FinishAsync(entry, request.Post, HttpStatusCode.Created, cancellationToken);
        if (result.IsSuccess)
            await transaction.CommitAsync(cancellationToken);
        return result;
    }

    /// <inheritdoc />
    public async Task<Result<SavedJournalEntryDto>> UpdateAsync(int id, UpdateJournalEntryRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Post && !currentUser.HasPermission(AccountingPermissions.JournalEntriesPost))
            return Result<SavedJournalEntryDto>.FailureKey(ErrorCodes.PermissionDenied, HttpStatusCode.Forbidden);
        if (!RowVersions.TryRead(request.RowVersion, out var rowVersion))
            return Result<SavedJournalEntryDto>.ValidationFailure(new Dictionary<string, string[]> { ["rowVersion"] = ["Common.InvalidBody"] });

        var entry = await context.journalEntries.Include(e => e.Details).FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (entry is null)
            return Result<SavedJournalEntryDto>.FailureKey(JournalErrorCodes.EntryNotFound, HttpStatusCode.NotFound);
        if (entry.Status != JournalEntryStatus.Draft)
            return Result<SavedJournalEntryDto>.FailureKey(JournalErrorCodes.NotDraft, HttpStatusCode.Conflict);
        if (await ValidateAsync(request, cancellationToken) is { } errors)
            return Result<SavedJournalEntryDto>.ValidationFailure(errors);

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        context.Entry(entry).Property(e => e.RowVersion).OriginalValue = rowVersion;
        context.journalEntriesDetails.RemoveRange(entry.Details);
        Apply(entry, request);
        // The row is written even when only the lines change, so its version guards those too.
        entry.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;
        await context.SaveChangesAsync(cancellationToken);

        var result = await FinishAsync(entry, request.Post, HttpStatusCode.OK, cancellationToken);
        if (result.IsSuccess)
            await transaction.CommitAsync(cancellationToken);
        return result;
    }

    /// <inheritdoc />
    public async Task<Result<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var entry = await context.journalEntries.Include(e => e.Details).FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (entry is null)
            return Result<bool>.FailureKey(JournalErrorCodes.EntryNotFound, HttpStatusCode.NotFound);
        if (entry.Status != JournalEntryStatus.Draft)
            return Result<bool>.FailureKey(JournalErrorCodes.NotDraft, HttpStatusCode.Conflict);

        context.journalEntriesDetails.RemoveRange(entry.Details);
        context.journalEntries.Remove(entry);
        await context.SaveChangesAsync(cancellationToken);
        return Result<bool>.SuccessKey(DraftDeleted, true);
    }

    /// <inheritdoc />
    public async Task<Result<SavedJournalEntryDto>> PostAsync(int id, PostJournalEntryRequest request, CancellationToken cancellationToken = default)
    {
        if (!RowVersions.TryRead(request.RowVersion, out var rowVersion))
            return Result<SavedJournalEntryDto>.ValidationFailure(new Dictionary<string, string[]> { ["rowVersion"] = ["Common.InvalidBody"] });

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var posted = await posting.PostDraftAsync(id, rowVersion, cancellationToken);
        if (!posted.IsSuccess)
            return Fail(posted);

        await transaction.CommitAsync(cancellationToken);
        return Saved(Posted, posted.Data!, HttpStatusCode.OK, posted.Data!.EntryNumber);
    }

    /// <inheritdoc />
    public async Task<Result<SavedJournalEntryDto>> ReverseAsync(int id, ReverseJournalEntryRequest request, CancellationToken cancellationToken = default)
    {
        var original = await context.journalEntries.AsNoTracking()
            .Where(e => e.Id == id)
            .Select(e => new { e.Id, e.EntryNumber, e.Status, e.IsSystemGenerated, e.SourceType })
            .FirstOrDefaultAsync(cancellationToken);
        if (original is null)
            return Result<SavedJournalEntryDto>.FailureKey(JournalErrorCodes.EntryNotFound, HttpStatusCode.NotFound);
        if (original.Status == JournalEntryStatus.Posted && ManualJournalRules.IsReversedFromDocument(original.IsSystemGenerated, original.SourceType))
            return Result<SavedJournalEntryDto>.FailureKey(
                JournalErrorCodes.SystemEntry, HttpStatusCode.Conflict, SourceName(original.SourceType) ?? string.Empty);

        var reason = request.Reason.Trim();
        var today = CompanyClock.Now(timeProvider).Date;

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var reversal = await posting.ReverseAsync(id, today, reason, cancellationToken);
        if (!reversal.IsSuccess)
            return Fail(reversal);

        auditTrail.Record(new AuditEvent(
            AuditAreas.Accounting, ReversedEvent, nameof(JournalEntries), original.Id.ToString(CultureInfo.InvariantCulture),
            original.EntryNumber, reason, [new AuditFieldChange(ReversedByField, null, reversal.Data!.EntryNumber)]));
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Saved(Reversed, reversal.Data, HttpStatusCode.Created, original.EntryNumber ?? string.Empty, reversal.Data.EntryNumber);
    }

    /// <summary>Posts the saved draft when asked, inside the caller's transaction.</summary>
    private async Task<Result<SavedJournalEntryDto>> FinishAsync(
        JournalEntries entry, bool post, HttpStatusCode status, CancellationToken cancellationToken)
    {
        if (!post)
            return Result<SavedJournalEntryDto>.SuccessKey(DraftSaved, new SavedJournalEntryDto(entry.Id, null), status);

        var posted = await posting.PostDraftAsync(entry.Id, entry.RowVersion, cancellationToken);
        if (!posted.IsSuccess)
            return Fail(posted);
        return Saved(Posted, posted.Data!, status, posted.Data!.EntryNumber);
    }

    /// <summary>
    /// Field errors of a manual entry (contract M3 §2.3), or null when it can be saved: the date,
    /// each line's amounts and account, and — when posting — two lines and balance.
    /// </summary>
    private async Task<Dictionary<string, string[]>?> ValidateAsync(SaveJournalEntryRequest request, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        var today = DateOnly.FromDateTime(CompanyClock.Now(timeProvider));

        if (request.EntryDate is { } date && ManualJournalRules.IsFuture(date, today))
            errors["entryDate"] = [JournalErrorCodes.FutureDate];
        if (request.ManualType is { } type && !Enum.IsDefined(type))
            errors["manualType"] = ["Common.InvalidValue"];
        if (string.IsNullOrWhiteSpace(request.Description))
            errors["description"] = ["Common.Required"];

        var lines = request.Lines;
        var accountIds = lines.Where(l => l.AccountId is not null).Select(l => l.AccountId!.Value).Distinct().ToList();
        var postable = (await context.Accounts.AsNoTracking()
                .Where(a => accountIds.Contains(a.Id) && a.IsLeaf && a.IsActive)
                .Select(a => a.Id)
                .ToListAsync(cancellationToken))
            .ToHashSet();

        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            if (line.AccountId is { } accountId && !postable.Contains(accountId))
                errors[$"lines[{i}].accountId"] = [JournalErrorCodes.AccountNotPostable];
            if (!ManualJournalRules.IsValidLine(new JournalAmounts(line.Debit, line.Credit)))
                errors[$"lines[{i}].{(line.Credit > 0 && line.Debit == 0 ? "credit" : "debit")}"] = [JournalErrorCodes.OneSideOnly];
        }

        if (request.Post && errors.Count == 0)
        {
            var amounts = lines.Select(l => new JournalAmounts(l.Debit, l.Credit)).ToList();
            switch (ManualJournalRules.PostBlocker(amounts))
            {
                case JournalPostBlock.TooFewLines:
                    errors["lines"] = [JournalErrorCodes.TooFewLines];
                    break;
                case JournalPostBlock.Unbalanced:
                    errors["lines"] = [UnbalancedText(ManualJournalRules.Difference(amounts))];
                    break;
            }
        }

        return errors.Count == 0 ? null : errors;
    }

    private static void Apply(JournalEntries entry, SaveJournalEntryRequest request)
    {
        entry.EntryDate = request.EntryDate!.Value.ToDateTime(TimeOnly.MinValue);
        entry.ManualType = request.ManualType;
        entry.ReferenceNo = string.IsNullOrWhiteSpace(request.ReferenceNo) ? null : request.ReferenceNo.Trim();
        entry.Desc = request.Description.Trim();
        entry.Details = request.Lines.Select(l => new JournalEntryDetails
        {
            AccountId = l.AccountId!.Value,
            Debit = l.Debit,
            Credit = l.Credit,
            Description = string.IsNullOrWhiteSpace(l.Description) ? null : l.Description.Trim()
        }).ToList();
    }

    /// <summary>Every line of <paramref name="entries"/>, newest entry first, lines in their order.</summary>
    private IQueryable<ExportRow> LineRows(IQueryable<JournalEntries> entries)
    {
        var ids = entries.Select(e => e.Id);
        return context.journalEntriesDetails.AsNoTracking()
            .Where(d => ids.Contains(d.JournalEntryId))
            .OrderByDescending(d => d.JournalEntry.EntryDate)
            .ThenByDescending(d => d.JournalEntryId)
            .ThenBy(d => d.Id)
            .Select(d => new ExportRow
            {
                EntryNumber = d.JournalEntry.EntryNumber,
                EntryDate = d.JournalEntry.EntryDate,
                Status = d.JournalEntry.Status,
                SourceType = d.JournalEntry.SourceType,
                Description = d.Description ?? d.JournalEntry.Desc,
                ReferenceNo = d.JournalEntry.ReferenceNo,
                CreatedByName = context.Users.Where(u => u.Id == d.JournalEntry.CreatedBy).Select(u => u.FullName).FirstOrDefault(),
                AccountCode = d.Account.AccountCode,
                AccountNameAr = d.Account.NameAr,
                AccountNameEn = d.Account.NameEn,
                Debit = d.Debit,
                Credit = d.Credit
            });
    }

    /// <summary>The header is <c>Journal.Column.{key}</c>; amounts get a total row.</summary>
    private ExportColumn Column(string key) => key switch
    {
        JournalExportColumns.EntryDate => new(localization.Resolve($"Journal.Column.{key}"), ExportColumnKind.Date),
        JournalExportColumns.Total or JournalExportColumns.Debit or JournalExportColumns.Credit
            => new(localization.Resolve($"Journal.Column.{key}"), ExportColumnKind.Money, Total: true),
        _ => new(localization.Resolve($"Journal.Column.{key}"), ExportColumnKind.Text)
    };

    private object? Cell(ExportRow row, string key, string language) => key switch
    {
        JournalExportColumns.EntryNumber => row.EntryNumber,
        JournalExportColumns.EntryDate => DateOnly.FromDateTime(row.EntryDate),
        JournalExportColumns.Status => localization.Resolve($"Journal.Status.{row.Status}"),
        JournalExportColumns.Source => SourceName(row.SourceType),
        JournalExportColumns.Description => row.Description,
        JournalExportColumns.ReferenceNo => row.ReferenceNo,
        JournalExportColumns.Total => row.Total,
        JournalExportColumns.CreatedBy => row.CreatedByName,
        JournalExportColumns.Account => row.AccountCode is null
            ? null
            : $"{row.AccountCode} {LocalizedNames.Pick(row.AccountNameAr ?? string.Empty, row.AccountNameEn, language)}",
        JournalExportColumns.Debit => row.Debit,
        JournalExportColumns.Credit => row.Credit,
        _ => null
    };

    /// <summary>The filters in effect, printed above the table.</summary>
    private async Task<IReadOnlyList<ExportFilter>> ExportFiltersAsync(JournalEntryExportQuery query, CancellationToken cancellationToken)
    {
        var list = new List<ExportFilter>();
        if (query.From is { } from)
            list.Add(new ExportFilter(localization.Resolve("Journal.Filter.From"), from.ToString(DateFormat, CultureInfo.InvariantCulture)));
        if (query.To is { } to)
            list.Add(new ExportFilter(localization.Resolve("Journal.Filter.To"), to.ToString(DateFormat, CultureInfo.InvariantCulture)));
        if (query.Status is { } status)
            list.Add(new ExportFilter(localization.Resolve("Journal.Column.status"), localization.Resolve($"Journal.Status.{status}")));
        if (query.Source is { } source)
            list.Add(new ExportFilter(localization.Resolve("Journal.Column.source"), SourceName(source)!));
        if (query.ManualType is { } type)
            list.Add(new ExportFilter(localization.Resolve("Journal.Filter.ManualType"), localization.Resolve($"Journal.ManualType.{type}")));
        if (query.AccountId is { } accountId)
        {
            var account = await context.Accounts.AsNoTracking()
                .Where(a => a.Id == accountId)
                .Select(a => new { a.AccountCode, a.NameAr, a.NameEn })
                .FirstOrDefaultAsync(cancellationToken);
            if (account is not null)
                list.Add(new ExportFilter(localization.Resolve("Journal.Column.account"),
                    $"{account.AccountCode} {LocalizedNames.Pick(account.NameAr, account.NameEn, localization.CurrentLanguage)}"));
        }
        if (query.Search?.Trim() is { Length: > 0 } search)
            list.Add(new ExportFilter(localization.Resolve("Journal.Filter.Search"), search));
        return list;
    }

    private IQueryable<JournalEntries> Filtered(IJournalEntryFilter filters)
    {
        var query = context.journalEntries.AsNoTracking();
        if (filters.From is { } from)
        {
            var fromDate = from.ToDateTime(TimeOnly.MinValue);
            query = query.Where(e => e.EntryDate >= fromDate);
        }
        if (filters.To is { } to)
        {
            var toDate = to.ToDateTime(TimeOnly.MinValue);
            query = query.Where(e => e.EntryDate <= toDate);
        }
        if (filters.Status is { } status)
            query = query.Where(e => e.Status == status);
        if (filters.Source is { } source)
            query = query.Where(e => e.SourceType == source);
        if (filters.ManualType is { } manualType)
            query = query.Where(e => e.ManualType == manualType);
        if (filters.AccountId is { } accountId)
            query = query.Where(e => e.Details.Any(d => d.AccountId == accountId));
        if (filters.Search?.Trim() is { Length: > 0 } term)
            query = query.Where(e => (e.EntryNumber != null && e.EntryNumber.Contains(term))
                || e.Desc.Contains(term)
                || (e.ReferenceNo != null && e.ReferenceNo.Contains(term)));
        return query;
    }

    private string? PostBlockedReason(IReadOnlyCollection<JournalAmounts> amounts)
    {
        if (!currentUser.HasPermission(AccountingPermissions.JournalEntriesPost))
            return localization.Resolve("Journal.PostBlocked.NoPermission");
        return ManualJournalRules.PostBlocker(amounts) switch
        {
            JournalPostBlock.TooFewLines => localization.Resolve("Journal.PostBlocked.TooFewLines"),
            JournalPostBlock.Unbalanced => localization.Resolve("Journal.PostBlocked.Unbalanced"),
            _ => null
        };
    }

    private string? ReverseBlockedReason(JournalReverseBlock block, JournalEntryRefDto? reversedBy) => block switch
    {
        JournalReverseBlock.Draft => localization.Resolve("Journal.ReverseBlocked.Draft"),
        JournalReverseBlock.System => localization.Resolve("Journal.ReverseBlocked.System"),
        JournalReverseBlock.IsReversal => localization.Resolve("Journal.ReverseBlocked.IsReversal"),
        JournalReverseBlock.Reversed => localization.Resolve("Journal.ReverseBlocked.Reversed", reversedBy?.EntryNumber ?? string.Empty),
        _ when !currentUser.HasPermission(AccountingPermissions.JournalEntriesReverse) => localization.Resolve("Journal.ReverseBlocked.NoPermission"),
        _ => null
    };

    private string UnbalancedText(decimal difference) => localization.Resolve(
        difference > 0 ? JournalErrorCodes.UnbalancedDebit : JournalErrorCodes.UnbalancedCredit,
        Math.Abs(difference).ToString("N2", CultureInfo.InvariantCulture));

    private string? SourceName(JournalSourceType? source)
        => source is { } value ? localization.Resolve($"Journal.Source.{value}") : null;

    /// <summary>A system entry opens its document; one without a document has no link (contract M3 §2.3).</summary>
    private static JournalLinkDto? DocumentLink(JournalSourceType? source, int? sourceId)
        => ManualJournalRules.HasDocument(source) && source is { } value && sourceId is { } id
            ? new JournalLinkDto(value.ToString(), id.ToString(CultureInfo.InvariantCulture))
            : null;

    private static DateTime? Utc(DateTime? value) => value is { } v ? DateTime.SpecifyKind(v, DateTimeKind.Utc) : null;

    private static Result<SavedJournalEntryDto> Saved(string messageKey, PostedJournalEntry entry, HttpStatusCode status, params object[] args)
        => new()
        {
            IsSuccess = true,
            StatusCode = status,
            MessageKey = messageKey,
            MessageArgs = args,
            Data = new SavedJournalEntryDto(entry.Id, entry.EntryNumber)
        };

    private static Result<SavedJournalEntryDto> Fail(Result<PostedJournalEntry> failure)
        => new()
        {
            IsSuccess = false,
            StatusCode = failure.StatusCode,
            MessageKey = failure.MessageKey,
            MessageArgs = failure.MessageArgs,
            Message = failure.Message
        };

    private sealed class ExportRow
    {
        public string? EntryNumber { get; init; }
        public DateTime EntryDate { get; init; }
        public JournalEntryStatus Status { get; init; }
        public JournalSourceType? SourceType { get; init; }
        public string Description { get; init; } = string.Empty;
        public string? ReferenceNo { get; init; }
        public decimal Total { get; init; }
        public string? CreatedByName { get; init; }
        public string? AccountCode { get; init; }
        public string? AccountNameAr { get; init; }
        public string? AccountNameEn { get; init; }
        public decimal? Debit { get; init; }
        public decimal? Credit { get; init; }
    }

    private sealed class EntryRow
    {
        public int Id { get; init; }
        public string? EntryNumber { get; init; }
        public DateTime EntryDate { get; init; }
        public JournalEntryStatus Status { get; init; }
        public JournalSourceType? SourceType { get; init; }
        public int? SourceId { get; init; }
        public ManualJournalType? ManualType { get; init; }
        public string Description { get; init; } = string.Empty;
        public string? ReferenceNo { get; init; }
        public decimal TotalDebit { get; init; }
        public decimal TotalCredit { get; init; }
        public string? CreatedByName { get; init; }
        public string? PostedByName { get; init; }
        public DateTime? PostedAt { get; init; }
        public JournalEntryRefDto? ReversedBy { get; init; }
        public JournalEntryRefDto? ReversalOf { get; init; }
    }
}
