using Domain.Common;
using Domain.Entities.Commonitems;

namespace Domain.Entities;

/// <summary>A one-level product category (contract M4 §1.2): deleted only while no product uses it, otherwise deactivated.</summary>
[Audited(AuditAreas.Inventory, ReferenceProperty = nameof(NameAr))]
public class ProductCategory : ReferenceEntity;
