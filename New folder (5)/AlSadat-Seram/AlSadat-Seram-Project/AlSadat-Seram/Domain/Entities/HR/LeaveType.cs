using Domain.Common;
using Domain.Entities.Commonitems;

namespace Domain.Entities.HR;

/// <summary>A kind of leave, e.g. «اعتيادية» (screen 77, contract M2 §1.4).</summary>
[Audited(AuditAreas.LeaveTypes, ReferenceProperty = nameof(NameAr))]
public class LeaveType : ReferenceEntity
{
    /// <summary>Fewest days a year.</summary>
    public const int MinAnnualDays = 1;

    /// <summary>Most days a year.</summary>
    public const int MaxAnnualDays = 365;

    /// <summary>Days a year; null = no limit. Only recorded until M9 uses it.</summary>
    public short? AnnualDays { get; set; }

    /// <summary>True when the employee is paid for these days.</summary>
    public bool IsPaid { get; set; }
}
