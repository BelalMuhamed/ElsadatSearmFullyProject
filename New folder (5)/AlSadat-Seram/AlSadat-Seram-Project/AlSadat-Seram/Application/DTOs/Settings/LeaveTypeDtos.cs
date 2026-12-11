using System.ComponentModel.DataAnnotations;
using Domain.Entities.HR;

namespace Application.DTOs.Settings;

/// <summary>A leave type on screen 77 (contract M2 §2.3).</summary>
/// <param name="Id">The leave type.</param>
/// <param name="Name">Its name in the request's language.</param>
/// <param name="NameAr">Arabic name, for the form.</param>
/// <param name="NameEn">English name, for the form.</param>
/// <param name="AnnualDays">Days a year; null = no limit.</param>
/// <param name="IsPaid">True when the days are paid.</param>
/// <param name="IsActive">False = not offered in new choices.</param>
/// <param name="CanDelete">False when a balance or a request uses it.</param>
public sealed record LeaveTypeDto(
    int Id, string Name, string NameAr, string? NameEn, short? AnnualDays, bool IsPaid, bool IsActive, bool CanDelete);

/// <summary>Adding or editing a leave type.</summary>
public sealed class LeaveTypeRequest : ReferenceNameRequest
{
    /// <summary>Days a year; null = no limit.</summary>
    [Range(LeaveType.MinAnnualDays, LeaveType.MaxAnnualDays, ErrorMessage = "LeaveType.InvalidDays")]
    public short? AnnualDays { get; set; }

    /// <summary>True when the days are paid.</summary>
    public bool IsPaid { get; set; }
}
