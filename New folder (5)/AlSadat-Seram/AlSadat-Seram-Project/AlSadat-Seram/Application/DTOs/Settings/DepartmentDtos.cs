namespace Application.DTOs.Settings;

/// <summary>A department on its screen (contract M2 §2.4).</summary>
/// <param name="Id">The department.</param>
/// <param name="Name">Its name in the request's language.</param>
/// <param name="NameAr">Arabic name, for the form.</param>
/// <param name="NameEn">English name, for the form.</param>
/// <param name="IsActive">False = not offered in new choices.</param>
/// <param name="Employees">Employees in it now.</param>
/// <param name="CanDelete">False when any employee is in it, even a deleted one.</param>
public sealed record DepartmentDto(
    int Id, string Name, string NameAr, string? NameEn, bool IsActive, int Employees, bool CanDelete);
