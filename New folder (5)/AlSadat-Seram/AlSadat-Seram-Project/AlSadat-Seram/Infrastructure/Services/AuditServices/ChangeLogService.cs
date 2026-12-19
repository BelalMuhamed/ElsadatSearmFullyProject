using Application.Common;
using Application.CommonPagination;
using Application.DTOs.Audit;
using Application.DTOs.Export;
using Application.DTOs.Files;
using Application.Services.contract.AuditTrail;
using Application.Services.contract.Export;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Domain.Entities.Audit;
using Infrastructure.Data;
using Infrastructure.Printing;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Net;
using System.Text.Json;

namespace Infrastructure.Services.AuditServices;

/// <inheritdoc cref="IChangeLogService" />
public sealed class ChangeLogService(
    AppDbContext context,
    ILocalizationService localization,
    IExportService export) : IChangeLogService
{
    private const string InvalidPeriod = "ChangeLog.InvalidPeriod";
    private const string SystemName = "ChangeLog.System";
    private const string EmptyValue = "ChangeLog.Empty";
    private const string DateFormat = "yyyy-MM-dd";
    private const string FileNamePrefix = "change-log";
    private const string ChangeSeparator = " · ";
    private const string ReferenceSeparator = ": ";

    /// <summary>Enum columns of the audited entities, looked up once per request.</summary>
    private readonly Dictionary<(string Entity, string Field), Type?> _enums = [];

    /// <inheritdoc />
    public async Task<Result<PagedResult<ChangeLogItemDto>>> ListAsync(ChangeLogQuery query, CancellationToken cancellationToken = default)
    {
        var filters = query.Filters();
        if (IsInvalid(filters))
            return Result<PagedResult<ChangeLogItemDto>>.FailureKey(InvalidPeriod, HttpStatusCode.BadRequest);

        var rows = await Rows(filters).ToPagedResultAsync(query, cancellationToken);
        return Result<PagedResult<ChangeLogItemDto>>.Success(
            new PagedResult<ChangeLogItemDto>([.. rows.Items.Select(ToDto)], rows.TotalCount, rows.Page, rows.PageSize), HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<ChangeLogFilterListsDto>> FiltersAsync(CancellationToken cancellationToken = default)
    {
        var users = await context.Users
            .AsNoTracking()
            .Where(u => context.AuditEntries.Any(a => a.UserId == u.Id))
            .OrderBy(u => u.FullName)
            .Select(u => new ChangeLogUserDto(u.Id, u.FullName))
            .ToListAsync(cancellationToken);
        if (await context.AuditEntries.AnyAsync(a => a.UserId == null, cancellationToken))
            users.Add(new ChangeLogUserDto(ChangeLogFilters.SystemUser, localization.Resolve(SystemName)));

        var codes = await context.AuditEntries.Select(a => a.Area).Distinct().ToListAsync(cancellationToken);
        var areas = codes.Select(code => new ChangeLogAreaDto(code, AreaName(code))).OrderBy(a => a.Name, StringComparer.CurrentCulture).ToList();
        return Result<ChangeLogFilterListsDto>.Success(new ChangeLogFilterListsDto(users, areas), HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<FileDownload>> ExportAsync(ChangeLogExportQuery query, CancellationToken cancellationToken = default)
    {
        var filters = query.Filters();
        if (IsInvalid(filters))
            return Result<FileDownload>.FailureKey(InvalidPeriod, HttpStatusCode.BadRequest);

        var keys = (query.Columns ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (keys.Count == 0)
            keys = [.. ChangeLogColumns.All];
        if (keys.FirstOrDefault(k => !ChangeLogColumns.All.Contains(k)) is { } unknown)
            return Result<FileDownload>.FailureKey("Export.UnknownColumn", HttpStatusCode.BadRequest, unknown);

        var rowsQuery = Rows(filters);
        if (query.Page is { } pageNumber && query.PageSize is { } size)
        {
            var paging = new PageRequest { Page = pageNumber, PageSize = size };
            rowsQuery = rowsQuery.Skip((paging.Page - 1) * paging.PageSize).Take(paging.PageSize);
        }
        // One row past the limit is enough for the export service to refuse (D45).
        var rows = await rowsQuery.Take(ExportLimits.MaxRows + 1).ToListAsync(cancellationToken);

        var table = new ExportTable(
            localization.Resolve("ChangeLog.Title"),
            FileNamePrefix,
            keys.Select(Column).ToList(),
            rows.Select(ToDto).Select(item => (IReadOnlyList<object?>)keys.Select(key => Cell(item, key)).ToList()).ToList(),
            await ExportFiltersAsync(filters, cancellationToken));
        return await export.ExportAsync(table, query.Format, cancellationToken);
    }

    private static bool IsInvalid(ChangeLogFilters filters) => filters.From > filters.To;

    /// <summary>The lines that match, newest first.</summary>
    private IQueryable<LogRow> Rows(ChangeLogFilters filters)
    {
        var query = context.AuditEntries.AsNoTracking();

        if (filters.UserId == ChangeLogFilters.SystemUser)
            query = query.Where(a => a.UserId == null);
        else if (!string.IsNullOrWhiteSpace(filters.UserId))
            query = query.Where(a => a.UserId == filters.UserId);

        if (!string.IsNullOrWhiteSpace(filters.Area))
            query = query.Where(a => a.Area == filters.Area);

        if (filters.From is { } from)
        {
            var start = CompanyClock.StartOfDayUtc(from);
            query = query.Where(a => a.OccurredAt >= start);
        }
        // The last day counts. Nothing is later than the calendar's own last day.
        if (filters.To is { } to && to < DateOnly.MaxValue)
        {
            var end = CompanyClock.StartOfDayUtc(to.AddDays(1));
            query = query.Where(a => a.OccurredAt < end);
        }

        if (filters.Search?.Trim() is { Length: > 0 } search)
            query = query.Where(a => a.Reference != null && a.Reference.Contains(search));

        return query
            .OrderByDescending(a => a.OccurredAt)
            .ThenByDescending(a => a.Id)
            .Select(a => new LogRow
            {
                Id = a.Id,
                OccurredAt = a.OccurredAt,
                UserId = a.UserId,
                UserName = a.UserName,
                Area = a.Area,
                Action = a.Action,
                EventKey = a.EventKey,
                EntityType = a.EntityType,
                EntityId = a.EntityId,
                Reference = a.Reference,
                Changes = a.Changes,
                Note = a.Note,
                // The last time it was deleted or brought back decides whether it can still be opened.
                LastFate = context.AuditEntries
                    .Where(f => f.EntityType == a.EntityType && f.EntityId == a.EntityId
                                && (f.Action == AuditAction.Deleted || f.Action == AuditAction.Restored))
                    .OrderByDescending(f => f.Id)
                    .Select(f => (AuditAction?)f.Action)
                    .FirstOrDefault()
            });
    }

    private ChangeLogItemDto ToDto(LogRow row) => new(
        row.Id,
        DateTime.SpecifyKind(row.OccurredAt, DateTimeKind.Utc),
        row.UserId,
        row.UserName ?? localization.Resolve(SystemName),
        row.Area,
        AreaName(row.Area),
        row.Action,
        Title(row),
        row.Reference,
        AuditChangeReader.Read(row.Changes).Select(c => Change(row.EntityType, c)).ToList(),
        row.Note,
        row.EntityId is null || row.LastFate == AuditAction.Deleted ? null : new ChangeLogLinkDto(row.EntityType, row.EntityId));

    private string Title(LogRow row)
    {
        // An event's {0} is its reference, e.g. «رحّل القيد JE-0093».
        if (row.EventKey is not null)
            return localization.Resolve(row.EventKey, row.Reference ?? string.Empty);
        return string.IsNullOrEmpty(row.Reference)
            ? localization.Resolve($"Audit.TitleNoName.{row.Action}")
            : localization.Resolve($"Audit.Title.{row.Action}", row.Reference);
    }

    private ChangeLogFieldDto Change(string entityType, StoredAuditChange change)
    {
        var enumType = EnumOf(entityType, change.Field);
        return new ChangeLogFieldDto(
            change.Field,
            FirstKnown(change.Field, $"Audit.Field.{entityType}.{change.Field}", $"Audit.Field.{change.Field}"),
            Value(change.Old, enumType),
            Value(change.New, enumType));
    }

    private string? Value(JsonElement value, Type? enumType)
    {
        if (value.ValueKind is JsonValueKind.True or JsonValueKind.False)
            return localization.Resolve(value.GetBoolean() ? "ChangeLog.Yes" : "ChangeLog.No");

        var text = AuditChangeReader.Text(value, enumType);
        // An event stores the member's name, a diffed column its number.
        return text is not null && enumType is not null
            ? FirstKnown(text, $"Audit.Value.{enumType.Name}.{text}")
            : text;
    }

    /// <summary>The property's enum, from the model; null when it isn't one or the entity is gone.</summary>
    private Type? EnumOf(string entityType, string field)
    {
        if (_enums.TryGetValue((entityType, field), out var known))
            return known;

        var type = context.Model.GetEntityTypes().FirstOrDefault(e => e.ClrType.Name == entityType)?.FindProperty(field)?.ClrType;
        type = type is null ? null : Nullable.GetUnderlyingType(type) ?? type;
        return _enums[(entityType, field)] = type is { IsEnum: true } ? type : null;
    }

    private string AreaName(string area) => FirstKnown(area, $"Audit.Area.{area}");

    /// <summary>The first key that has a text, or <paramref name="fallback"/>.</summary>
    private string FirstKnown(string fallback, params string[] keys)
    {
        foreach (var key in keys)
        {
            var text = localization.Resolve(key);
            if (text != key)
                return text;
        }
        return fallback;
    }

    /// <summary>The header is <c>ChangeLog.Column.{key}</c> in the request's language.</summary>
    private ExportColumn Column(string key) => new(
        localization.Resolve($"ChangeLog.Column.{key}"),
        key == ChangeLogColumns.OccurredAt ? ExportColumnKind.DateTime : ExportColumnKind.Text);

    private object? Cell(ChangeLogItemDto item, string key) => key switch
    {
        ChangeLogColumns.OccurredAt => item.OccurredAt,
        ChangeLogColumns.User => item.UserName,
        ChangeLogColumns.Area => item.AreaName,
        // An event's sentence doesn't name what it is about: «غيّر فئة المستخدم: منى».
        ChangeLogColumns.Title => item.Action == AuditAction.Event && item.Reference is { Length: > 0 } reference
            ? item.Title + ReferenceSeparator + reference
            : item.Title,
        ChangeLogColumns.Changes => string.Join(ChangeSeparator, item.Changes.Select(c => localization.Resolve(
            "ChangeLog.Change", c.Label, c.Old ?? localization.Resolve(EmptyValue), c.New ?? localization.Resolve(EmptyValue)))),
        ChangeLogColumns.Note => item.Note,
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, "Unknown export column.")
    };

    /// <summary>The filters printed above the table.</summary>
    private async Task<IReadOnlyList<ExportFilter>> ExportFiltersAsync(ChangeLogFilters filters, CancellationToken cancellationToken)
    {
        var list = new List<ExportFilter>();
        if (!string.IsNullOrWhiteSpace(filters.UserId))
        {
            var name = filters.UserId == ChangeLogFilters.SystemUser
                ? localization.Resolve(SystemName)
                : await context.Users.Where(u => u.Id == filters.UserId).Select(u => u.FullName).FirstOrDefaultAsync(cancellationToken);
            list.Add(new ExportFilter(localization.Resolve("ChangeLog.Column.user"), name ?? filters.UserId));
        }
        if (!string.IsNullOrWhiteSpace(filters.Area))
            list.Add(new ExportFilter(localization.Resolve("ChangeLog.Column.area"), AreaName(filters.Area)));
        if (filters.From is { } from)
            list.Add(new ExportFilter(localization.Resolve("ChangeLog.Filter.From"), from.ToString(DateFormat, CultureInfo.InvariantCulture)));
        if (filters.To is { } to)
            list.Add(new ExportFilter(localization.Resolve("ChangeLog.Filter.To"), to.ToString(DateFormat, CultureInfo.InvariantCulture)));
        if (filters.Search?.Trim() is { Length: > 0 } search)
            list.Add(new ExportFilter(localization.Resolve("ChangeLog.Filter.Search"), search));
        return list;
    }

    /// <summary>What the list reads per line, before the texts are picked for the request's language.</summary>
    private sealed class LogRow
    {
        public long Id { get; init; }
        public DateTime OccurredAt { get; init; }
        public string? UserId { get; init; }
        public string? UserName { get; init; }
        public string Area { get; init; } = string.Empty;
        public AuditAction Action { get; init; }
        public string? EventKey { get; init; }
        public string EntityType { get; init; } = string.Empty;
        public string? EntityId { get; init; }
        public string? Reference { get; init; }
        public string? Changes { get; init; }
        public string? Note { get; init; }
        public AuditAction? LastFate { get; init; }
    }
}
