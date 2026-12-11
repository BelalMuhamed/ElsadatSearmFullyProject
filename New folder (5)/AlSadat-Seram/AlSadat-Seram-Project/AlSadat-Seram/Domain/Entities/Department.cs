using Domain.Common;
using Domain.Entities.Commonitems;

namespace Domain.Entities;

/// <summary>A department employees belong to (D100, contract M2 §1.6).</summary>
[Audited(AuditAreas.Departments, ReferenceProperty = nameof(NameAr))]
public class Department : ReferenceEntity;
