namespace Application.DTOs.Settings;

/// <summary>A city on the Regions screen (76, contract M2 §2.1).</summary>
/// <param name="Id">The city.</param>
/// <param name="Name">Its name in the request's language.</param>
/// <param name="NameAr">Arabic name, for the form.</param>
/// <param name="NameEn">English name, for the form.</param>
/// <param name="IsActive">False = not offered in new choices.</param>
/// <param name="Customers">Customers living in it.</param>
/// <param name="Representatives">Sales reps whose areas include it.</param>
/// <param name="CanDelete">False when anything uses it, even a deleted record.</param>
public sealed record CityDto(
    int Id, string Name, string NameAr, string? NameEn, bool IsActive, int Customers, int Representatives, bool CanDelete);

/// <summary>A governorate with its cities.</summary>
/// <param name="Id">The governorate.</param>
/// <param name="Name">Its name in the request's language.</param>
/// <param name="NameAr">Arabic name, for the form.</param>
/// <param name="NameEn">English name, for the form.</param>
/// <param name="IsActive">False = none of its cities is offered in new choices.</param>
/// <param name="Cities">Its cities by name, inactive ones too. It can be deleted when there are none.</param>
public sealed record GovernorateDto(
    int Id, string Name, string NameAr, string? NameEn, bool IsActive, IReadOnlyList<CityDto> Cities);
