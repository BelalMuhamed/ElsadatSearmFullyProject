using Application.DTOs.Export;
using Application.DTOs.Settings;
using Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.DTOs.FinanceDtos;

/// <summary>One row of the chart of accounts, flat (contract M3 §2.1); the client builds the tree from <c>parentId</c>.</summary>
/// <param name="Balance">Its balance with every sub-account, posted lines only, in its natural direction.</param>
/// <param name="IsMatch">False when it is only shown as the way to an account that matched the search.</param>
public sealed record AccountTreeItemDto(
    int Id,
    int? ParentId,
    string Code,
    string Name,
    string Type,
    int Depth,
    bool IsLeaf,
    bool IsActive,
    bool IsSystem,
    string Kind,
    decimal Balance,
    bool IsMatch);

/// <summary>The party an account belongs to (customer, supplier, sales rep).</summary>
/// <param name="Kind"><c>Customer</c>, <c>Supplier</c> or <c>Representative</c>.</param>
/// <param name="Id">The party's id as text (a customer's user id, a supplier's id, a rep's code).</param>
public sealed record LinkedPartyDto(string Kind, string Id, string Name);

/// <summary>An account's panel on screen 39 (contract M3 §2.1); every <c>canX: false</c> comes with its reason.</summary>
/// <param name="AllowsCashOrBank">A sub-account added under it may be a treasury or a bank (D116).</param>
public sealed record AccountDetailDto(
    int Id,
    string Code,
    string Name,
    string NameAr,
    string? NameEn,
    string Type,
    string Nature,
    string? ParentName,
    string Kind,
    bool AllowsCashOrBank,
    bool IsLeaf,
    bool IsActive,
    bool IsSystem,
    decimal Balance,
    int ChildCount,
    bool ChildrenAreAutomatic,
    string? SystemNote,
    bool CanAddChild,
    string? AddChildBlockedReason,
    bool CanDeactivate,
    string? DeactivateBlockedReason,
    bool CanActivate,
    string? ActivateBlockedReason,
    LinkedPartyDto? LinkedParty);

/// <summary>A new sub-account: its parent, its names and, under «النقدية والبنوك», whether it is a treasury or a bank.</summary>
public sealed class CreateAccountRequest : ReferenceNameRequest
{
    /// <summary>The account it goes under.</summary>
    [Required(ErrorMessage = "Common.Required")]
    public int? ParentId { get; set; }

    /// <summary><c>Cash</c> or <c>Bank</c> under «النقدية والبنوك»; empty = a normal account.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter<AccountKind>))]
    public AccountKind? Kind { get; set; }
}

/// <summary>The account that was created.</summary>
public sealed record CreatedAccountDto(int Id, string Code);

/// <summary>The tree as Excel or PDF (contract M3 §2.1).</summary>
public sealed class AccountTreeExportQuery
{
    public ExportFormat Format { get; set; } = ExportFormat.Excel;

    /// <summary>Column keys separated by commas (<see cref="AccountTreeColumns"/>); empty = all.</summary>
    public string? Columns { get; set; }
}

/// <summary>The columns of the tree export.</summary>
public static class AccountTreeColumns
{
    public const string Code = "code";
    public const string Name = "name";
    public const string Type = "type";
    public const string Balance = "balance";
    public const string IsActive = "isActive";

    /// <summary>Every column, in the table's order.</summary>
    public static readonly IReadOnlyList<string> All = [Code, Name, Type, Balance, IsActive];
}

/// <summary>Which accounts a form offers (contract M3 §2.4).</summary>
public enum AccountLookupPurpose
{
    /// <summary>Every active leaf: lines of a manual entry (screen 38).</summary>
    Posting = 1,

    /// <summary>Treasuries and banks: «الخزنة» / «دفعته منين» (M8).</summary>
    Payment = 2,

    /// <summary>Leaves under «مصروفات تشغيل» and «مصروفات بيع وتوزيع»: an expense's item (M8).</summary>
    Expense = 3
}

/// <summary>An account in a form's list: code and name, no balance.</summary>
/// <param name="IsPostable">
/// False for a parent whose name or code matched the search: shown as a locked header above its accounts,
/// never picked (D122).
/// </param>
public sealed record AccountLookupDto(int Id, string Code, string Name, string Kind, bool IsPostable);

/// <summary>The search of a form's account list.</summary>
public sealed class AccountLookupQuery
{
    /// <summary>The most accounts one answer holds.</summary>
    public const int MaxItems = 50;

    /// <summary>The longest search text.</summary>
    public const int SearchMaxLength = 100;

    /// <summary>The most parents a search opens (their accounts are listed under them, D122).</summary>
    public const int MaxParents = 10;

    public AccountLookupPurpose Purpose { get; set; } = AccountLookupPurpose.Posting;

    /// <summary>Part of the name or the start of the code.</summary>
    [MaxLength(SearchMaxLength, ErrorMessage = "Common.TooLong")]
    public string? Search { get; set; }

    /// <summary>The account the form already holds, listed even if it no longer fits.</summary>
    public int? IncludeId { get; set; }
}

/// <summary>The system parent a party's own account goes under (contract M3 §2.4).</summary>
public enum PartyAccountParent
{
    Customers = 1,
    Suppliers = 2,
    RepCustody = 3
}
