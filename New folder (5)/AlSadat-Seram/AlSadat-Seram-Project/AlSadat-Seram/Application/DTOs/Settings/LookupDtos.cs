namespace Application.DTOs.Settings;

/// <summary>One choice of a list (contract M2 §2.5).</summary>
/// <param name="Id">The value.</param>
/// <param name="Name">Its name in the request's language.</param>
public sealed record LookupDto(int Id, string Name);

/// <summary>A governorate and the cities to pick from.</summary>
/// <param name="Id">The governorate.</param>
/// <param name="Name">Its name in the request's language.</param>
/// <param name="Cities">Its cities.</param>
public sealed record RegionLookupDto(int Id, string Name, IReadOnlyList<LookupDto> Cities);

/// <summary>The general discounts, in percent: what a customer without their own gets (contract M5 §2.5).</summary>
/// <param name="First">The first discount.</param>
/// <param name="Second">The second discount.</param>
/// <param name="Third">The third discount.</param>
public sealed record GeneralDiscountsDto(decimal First, decimal Second, decimal Third);

/// <summary>The VAT rate a new invoice starts with (contract M6 §2.9, D10).</summary>
/// <param name="VatRate">In percent, 0–100.</param>
public sealed record VatRateDto(decimal VatRate);

/// <summary>A leave type to pick.</summary>
/// <param name="Id">The leave type.</param>
/// <param name="Name">Its name in the request's language.</param>
/// <param name="IsPaid">True when the days are paid.</param>
public sealed record LeaveTypeLookupDto(int Id, string Name, bool IsPaid);
