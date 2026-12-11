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

/// <summary>A leave type to pick.</summary>
/// <param name="Id">The leave type.</param>
/// <param name="Name">Its name in the request's language.</param>
/// <param name="IsPaid">True when the days are paid.</param>
public sealed record LeaveTypeLookupDto(int Id, string Name, bool IsPaid);
