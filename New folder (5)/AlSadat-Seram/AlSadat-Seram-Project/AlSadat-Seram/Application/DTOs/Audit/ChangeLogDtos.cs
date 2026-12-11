using System.ComponentModel.DataAnnotations;
using Application.CommonPagination;
using Application.DTOs.Export;
using Domain.Entities.Audit;

namespace Application.DTOs.Audit;

/// <summary>The filters of the change log (screen 78, contract M2 §2.6); all optional.</summary>
/// <param name="UserId">Who; <see cref="SystemUser"/> for the system.</param>
/// <param name="Area">The screen, from <c>Domain.Common.AuditAreas</c>.</param>
/// <param name="From">First day, on the company's clock.</param>
/// <param name="To">Last day, included.</param>
/// <param name="Search">Part of the document number or name.</param>
public sealed record ChangeLogFilters(string? UserId, string? Area, DateOnly? From, DateOnly? To, string? Search)
{
    /// <summary>The <see cref="UserId"/> that means «السيستم»: lines nobody signed in made.</summary>
    public const string SystemUser = "system";

    /// <summary>Longest search text.</summary>
    public const int SearchMaxLength = 100;
}

/// <summary>A page of the change log.</summary>
public sealed class ChangeLogQuery : PageRequest
{
    public string? UserId { get; set; }

    public string? Area { get; set; }

    public DateOnly? From { get; set; }

    public DateOnly? To { get; set; }

    [StringLength(ChangeLogFilters.SearchMaxLength, ErrorMessage = "Common.TooLong")]
    public string? Search { get; set; }

    /// <summary>The filters alone.</summary>
    public ChangeLogFilters Filters() => new(UserId, Area, From, To, Search);
}

/// <summary>Exporting the change log (D59): the same filters, every row or one page.</summary>
public sealed class ChangeLogExportQuery
{
    public string? UserId { get; set; }

    public string? Area { get; set; }

    public DateOnly? From { get; set; }

    public DateOnly? To { get; set; }

    [StringLength(ChangeLogFilters.SearchMaxLength, ErrorMessage = "Common.TooLong")]
    public string? Search { get; set; }

    public ExportFormat Format { get; set; } = ExportFormat.Excel;

    /// <summary>Column keys separated by commas, in the table's order (<see cref="ChangeLogColumns"/>); empty = all.</summary>
    public string? Columns { get; set; }

    /// <summary>With <see cref="PageSize"/>: that page only.</summary>
    public int? Page { get; set; }

    public int? PageSize { get; set; }

    /// <summary>The filters alone.</summary>
    public ChangeLogFilters Filters() => new(UserId, Area, From, To, Search);
}

/// <summary>The columns the change log exports.</summary>
public static class ChangeLogColumns
{
    public const string OccurredAt = "occurredAt";
    public const string User = "user";
    public const string Area = "area";
    public const string Title = "title";
    public const string Changes = "changes";
    public const string Note = "note";

    /// <summary>Every column, in the screen's order.</summary>
    public static IReadOnlyList<string> All { get; } = [OccurredAt, User, Area, Title, Changes, Note];
}

/// <summary>One field before and after.</summary>
/// <param name="Field">The property's name.</param>
/// <param name="Label">What the reader sees.</param>
/// <param name="Old">Before; null when it was empty.</param>
/// <param name="New">After; null when it became empty.</param>
public sealed record ChangeLogFieldDto(string Field, string Label, string? Old, string? New);

/// <summary>What «افتح» opens; the frontend turns the kind into a page (D78).</summary>
/// <param name="Kind">The entity's name.</param>
/// <param name="Id">Its id.</param>
public sealed record ChangeLogLinkDto(string Kind, string Id);

/// <summary>One line of the change log.</summary>
/// <param name="Id">The line.</param>
/// <param name="OccurredAt">When (UTC).</param>
/// <param name="UserId">Who; null for the system.</param>
/// <param name="UserName">Their name at the time, or «السيستم».</param>
/// <param name="Area">The screen's key.</param>
/// <param name="AreaName">The screen's name in the request's language.</param>
/// <param name="Action">What kind of change.</param>
/// <param name="Title">The sentence, e.g. «عدّل «نايل»».</param>
/// <param name="Reference">The document number or name it is about.</param>
/// <param name="Changes">Fields before and after.</param>
/// <param name="Note">What the user wrote, e.g. a reason.</param>
/// <param name="Link">What to open; null when it was deleted.</param>
public sealed record ChangeLogItemDto(
    long Id, DateTime OccurredAt, string? UserId, string UserName, string Area, string AreaName,
    AuditAction Action, string Title, string? Reference, IReadOnlyList<ChangeLogFieldDto> Changes, string? Note, ChangeLogLinkDto? Link);

/// <summary>A person to filter by.</summary>
/// <param name="Id">Their id, or <see cref="ChangeLogFilters.SystemUser"/>.</param>
/// <param name="Name">Their name.</param>
public sealed record ChangeLogUserDto(string Id, string Name);

/// <summary>A screen to filter by.</summary>
/// <param name="Code">Its key.</param>
/// <param name="Name">Its name in the request's language.</param>
public sealed record ChangeLogAreaDto(string Code, string Name);

/// <summary>The choices of the two filter lists: only those with lines in the log.</summary>
/// <param name="Users">People, by name.</param>
/// <param name="Areas">Screens, by name.</param>
public sealed record ChangeLogFilterListsDto(IReadOnlyList<ChangeLogUserDto> Users, IReadOnlyList<ChangeLogAreaDto> Areas);
