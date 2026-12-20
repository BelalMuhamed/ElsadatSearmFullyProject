using Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.DTOs.Parties;

/// <summary>The balance filter of the customers list.</summary>
public enum CustomerBalanceFilter
{
    /// <summary>عليه.</summary>
    Owes = 1,

    /// <summary>ليه.</summary>
    Credit = 2,

    Zero = 3
}

/// <summary>The customers list filters (contract M5 §2.1).</summary>
public sealed class CustomerListQuery : PartyListQuery
{
    public CustomerType? Type { get; set; }

    public UserStatus? Status { get; set; }

    /// <summary>Needs <c>Sales.Customers.ViewBalance</c>.</summary>
    public CustomerBalanceFilter? Balance { get; set; }

    /// <summary>The filters alone, shared with the export.</summary>
    public CustomerFilters Filters() => new(Search, GovernorateId, CityId, Type, Status, Balance);
}

/// <summary>The customers list as Excel or PDF.</summary>
public sealed class CustomerExportQuery : PartyExportQuery
{
    public CustomerType? Type { get; set; }

    public UserStatus? Status { get; set; }

    /// <inheritdoc cref="CustomerListQuery.Balance" />
    public CustomerBalanceFilter? Balance { get; set; }

    /// <inheritdoc cref="CustomerListQuery.Filters" />
    public CustomerFilters Filters() => new(Search, GovernorateId, CityId, Type, Status, Balance);
}

/// <summary>What the list and its export filter by.</summary>
public sealed record CustomerFilters(
    string? Search, int? GovernorateId, int? CityId, CustomerType? Type, UserStatus? Status, CustomerBalanceFilter? Balance);

/// <summary>A row of the customers list (screen 26).</summary>
/// <param name="Balance">Debit − credit: positive = they owe us. Null without <c>Sales.Customers.ViewBalance</c>.</param>
public sealed record CustomerListItemDto(
    int Id,
    string Name,
    [property: JsonConverter(typeof(JsonStringEnumConverter<CustomerType>))] CustomerType Type,
    string Phone,
    string? CityName,
    decimal? Balance,
    int Points,
    [property: JsonConverter(typeof(JsonStringEnumConverter<UserStatus>))] UserStatus Status);

/// <summary>One of the customer's three discounts.</summary>
/// <param name="Order">1, 2 or 3.</param>
/// <param name="Special">The customer's own; null = none, the general one applies.</param>
/// <param name="Effective">What an invoice starts with.</param>
public sealed record CustomerDiscountDto(int Order, decimal? Special, decimal Effective);

/// <summary>The customer's file: its head and the «البيانات» tab (screen 27).</summary>
public sealed record CustomerDetailsDto(
    int Id,
    string Name,
    [property: JsonConverter(typeof(JsonStringEnumConverter<CustomerType>))] CustomerType Type,
    string Phone,
    int? GovernorateId,
    string? GovernorateName,
    int? CityId,
    string? CityName,
    string? Address,
    IReadOnlyList<CustomerDiscountDto> Discounts,
    decimal? Balance,
    int Points,
    [property: JsonConverter(typeof(JsonStringEnumConverter<UserStatus>))] UserStatus Status,
    string? SuspendedReason,
    DateTime? LastLoginAt,
    DateTime CreatedAt,
    string? CreatedBy);

/// <summary>Add or edit a customer (contract M5 §2.1).</summary>
public sealed class SaveCustomerRequest
{
    /// <summary>Longest name.</summary>
    public const int NameMaxLength = 200;

    /// <summary>Longest address.</summary>
    public const int AddressMaxLength = 500;

    /// <summary>Longest phone as typed, before it is cleaned.</summary>
    public const int PhoneMaxLength = 30;

    [Required(ErrorMessage = "Common.Required")]
    [StringLength(NameMaxLength, ErrorMessage = "Common.TooLong")]
    public string Name { get; set; } = string.Empty;

    /// <summary>The login id; any common way of writing it is accepted (<c>PhoneNumbers.Normalize</c>).</summary>
    [Required(ErrorMessage = "Common.Required")]
    [StringLength(PhoneMaxLength, ErrorMessage = "Common.TooLong")]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Common.Required")]
    [EnumDataType(typeof(CustomerType), ErrorMessage = "Common.InvalidValue")]
    [JsonConverter(typeof(JsonStringEnumConverter<CustomerType>))]
    public CustomerType? Type { get; set; }

    public int? CityId { get; set; }

    [StringLength(AddressMaxLength, ErrorMessage = "Common.TooLong")]
    public string? Address { get; set; }

    /// <summary>Percent. Null = the general discount, 0 = no discount (D158).</summary>
    [Range(0, 100, ErrorMessage = "Party.InvalidDiscount")]
    public decimal? FirstDiscount { get; set; }

    /// <inheritdoc cref="FirstDiscount" />
    [Range(0, 100, ErrorMessage = "Party.InvalidDiscount")]
    public decimal? SecondDiscount { get; set; }

    /// <inheritdoc cref="FirstDiscount" />
    [Range(0, 100, ErrorMessage = "Party.InvalidDiscount")]
    public decimal? ThirdDiscount { get; set; }
}

/// <summary>Who already has a phone number. Both null when it belongs to an account that isn't a customer.</summary>
public sealed record CustomerPhoneOwnerDto(string? Name, int? CustomerId);

/// <summary>The keys of the customers export columns.</summary>
public static class CustomerExportColumns
{
    public const string Name = "name";
    public const string Type = "type";
    public const string Phone = "phone";
    public const string Governorate = "governorate";
    public const string City = "city";
    public const string Address = "address";
    public const string Balance = "balance";
    public const string Points = "points";
    public const string Status = "status";

    /// <summary>Every column, in the table's order.</summary>
    public static readonly IReadOnlyList<string> All = [Name, Type, Phone, Governorate, City, Address, Balance, Points, Status];
}
