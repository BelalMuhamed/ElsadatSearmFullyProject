using Application.CommonPagination;
using Domain.Entities;
using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Parties;

/// <summary>The balance filter of the suppliers list.</summary>
public enum SupplierBalanceFilter
{
    /// <summary>علينا ليه.</summary>
    Payable = 1,

    /// <summary>لينا عنده.</summary>
    Receivable = 2,

    Zero = 3
}

/// <summary>The suppliers list filters (contract M5 §2.2).</summary>
public sealed class SupplierListQuery : PartyListQuery
{
    public bool? IsActive { get; set; }

    /// <summary>Needs <c>Purchases.Suppliers.ViewBalance</c>.</summary>
    public SupplierBalanceFilter? Balance { get; set; }

    /// <summary>The filters alone, shared with the export.</summary>
    public SupplierFilters Filters() => new(Search, GovernorateId, CityId, IsActive, Balance);
}

/// <summary>The suppliers list as Excel or PDF.</summary>
public sealed class SupplierExportQuery : PartyExportQuery
{
    public bool? IsActive { get; set; }

    /// <inheritdoc cref="SupplierListQuery.Balance" />
    public SupplierBalanceFilter? Balance { get; set; }

    /// <inheritdoc cref="SupplierListQuery.Filters" />
    public SupplierFilters Filters() => new(Search, GovernorateId, CityId, IsActive, Balance);
}

/// <summary>What the list and its export filter by.</summary>
public sealed record SupplierFilters(string? Search, int? GovernorateId, int? CityId, bool? IsActive, SupplierBalanceFilter? Balance);

/// <summary>A row of the suppliers list (screen 28).</summary>
/// <param name="Balance">Credit − debit: positive = we owe them. Null without <c>Purchases.Suppliers.ViewBalance</c>.</param>
/// <param name="Supplies">Up to three product categories from their invoices, the most frequent first (contract M6 §2.9). Null without <c>Purchases.Invoices.View</c>.</param>
/// <param name="LastInvoiceAt">The date of their latest invoice, a draft included. Null when none, and without <c>Purchases.Invoices.View</c>.</param>
public sealed record SupplierListItemDto(
    int Id, string Name, string Phone, string? CityName, decimal? Balance, bool IsActive, IReadOnlyList<string>? Supplies, DateOnly? LastInvoiceAt);

/// <summary>The line above the suppliers list, over every supplier whatever the filters.</summary>
/// <param name="TotalPayable">What we owe; a supplier who owes us isn't subtracted. Null without <c>Purchases.Suppliers.ViewBalance</c>.</param>
public sealed record SupplierSummaryDto(int SupplierCount, decimal? TotalPayable);

/// <summary><c>GET /api/suppliers</c>: one page and the summary.</summary>
public sealed record SupplierListDto(PagedResult<SupplierListItemDto> Suppliers, SupplierSummaryDto Summary);

/// <summary>The head of the supplier's file (screen 29).</summary>
public sealed record SupplierDetailsDto(
    int Id,
    string Name,
    string Phone,
    int? GovernorateId,
    string? GovernorateName,
    int? CityId,
    string? CityName,
    string? Address,
    decimal? Balance,
    bool IsActive,
    DateTime CreatedAt,
    string? CreatedBy);

/// <summary>Add or edit a supplier (contract M5 §2.2).</summary>
public sealed class SaveSupplierRequest
{
    /// <summary>Longest phone as typed, before it is cleaned.</summary>
    public const int PhoneMaxLength = 30;

    [Required(ErrorMessage = "Common.Required")]
    [StringLength(Supplier.NameMaxLength, ErrorMessage = "Common.TooLong")]
    public string Name { get; set; } = string.Empty;

    /// <summary>A mobile, or a landline with its area code.</summary>
    [Required(ErrorMessage = "Common.Required")]
    [StringLength(PhoneMaxLength, ErrorMessage = "Common.TooLong")]
    public string Phone { get; set; } = string.Empty;

    public int? CityId { get; set; }

    [StringLength(Supplier.AddressMaxLength, ErrorMessage = "Common.TooLong")]
    public string? Address { get; set; }
}

/// <summary>The supplier who already has a phone number.</summary>
public sealed record SupplierPhoneOwnerDto(string Name, int SupplierId);

/// <summary>Which suppliers a form may pick (contract M6 §2.9).</summary>
public enum SupplierLookupPurpose
{
    /// <summary>A new purchase: active suppliers.</summary>
    Purchase = 1,

    /// <summary>Filters: every supplier, the inactive ones too.</summary>
    Any = 2
}

/// <summary>The suppliers picker's query.</summary>
public sealed class SupplierLookupQuery
{
    /// <summary>The most suppliers one answer holds.</summary>
    public const int MaxItems = 50;

    public SupplierLookupPurpose Purpose { get; set; } = SupplierLookupPurpose.Any;

    /// <summary>Part of the name or of the phone number.</summary>
    [StringLength(PartyListQuery.SearchMaxLength, ErrorMessage = "Common.TooLong")]
    public string? Search { get; set; }

    /// <summary>The supplier the form already holds, listed even if they no longer fit.</summary>
    public int? IncludeId { get; set; }
}

/// <summary>A supplier in a picker.</summary>
/// <param name="Balance">As in the list; null without <c>Purchases.Suppliers.ViewBalance</c>.</param>
public sealed record SupplierLookupDto(int Id, string Name, string Phone, decimal? Balance);

/// <summary>The keys of the suppliers export columns.</summary>
public static class SupplierExportColumns
{
    public const string Name = "name";
    public const string Phone = "phone";
    public const string Governorate = "governorate";
    public const string City = "city";
    public const string Address = "address";
    public const string Balance = "balance";
    public const string Supplies = "supplies";
    public const string LastInvoice = "lastInvoice";
    public const string IsActive = "isActive";

    /// <summary>Every column, in the table's order.</summary>
    public static readonly IReadOnlyList<string> All = [Name, Phone, Governorate, City, Address, Supplies, Balance, LastInvoice, IsActive];
}
