using Application.CommonPagination;
using Application.DTOs.Export;

namespace Application.DTOs.FinanceDtos;

/// <summary>The statement period and page (contract M3 §2.2): no dates = this month up to today.</summary>
public sealed class AccountStatementQuery : PageRequest
{
    /// <summary>First entry date included; default the first day of this month.</summary>
    public DateOnly? From { get; set; }

    /// <summary>Last entry date included; default today.</summary>
    public DateOnly? To { get; set; }
}

/// <summary>The statement as Excel or PDF: the opening balance first, the totals last.</summary>
public sealed class AccountStatementExportQuery
{
    /// <summary>First entry date included; default the first day of this month.</summary>
    public DateOnly? From { get; set; }

    /// <summary>Last entry date included; default today.</summary>
    public DateOnly? To { get; set; }

    public ExportFormat Format { get; set; } = ExportFormat.Excel;

    /// <summary>Column keys separated by commas (<see cref="AccountStatementColumns"/>); empty = all.</summary>
    public string? Columns { get; set; }
}

/// <summary>The statement period for the A4 print.</summary>
public sealed class AccountStatementPrintQuery
{
    /// <summary>First entry date included; default the first day of this month.</summary>
    public DateOnly? From { get; set; }

    /// <summary>Last entry date included; default today.</summary>
    public DateOnly? To { get; set; }
}

/// <summary>The columns of the statement export.</summary>
public static class AccountStatementColumns
{
    public const string EntryDate = "entryDate";
    public const string EntryNumber = "entryNumber";
    public const string Account = "account";
    public const string Description = "description";
    public const string Debit = "debit";
    public const string Credit = "credit";
    public const string Balance = "balance";

    /// <summary>Every column, in the table's order.</summary>
    public static readonly IReadOnlyList<string> All = [EntryDate, EntryNumber, Account, Description, Debit, Credit, Balance];
}

/// <summary>The account a statement is for.</summary>
public sealed record StatementAccountDto(int Id, string Code, string Name, string Nature, bool IsLeaf);

/// <summary>One posted line, with the running balance up to it (right on any page, C14).</summary>
public sealed record StatementLineDto(
    int EntryId,
    string? EntryNumber,
    DateOnly EntryDate,
    string AccountCode,
    string AccountName,
    string? Description,
    string? SourceType,
    string? SourceName,
    JournalLinkDto Link,
    decimal Debit,
    decimal Credit,
    decimal Balance);

/// <summary>An account's movement in a period (contract M3 §2.2): balances in the account's normal direction.</summary>
public sealed record AccountStatementDto(
    StatementAccountDto Account,
    DateOnly From,
    DateOnly To,
    decimal OpeningBalance,
    decimal TotalDebit,
    decimal TotalCredit,
    decimal ClosingBalance,
    PagedResult<StatementLineDto> Lines);
