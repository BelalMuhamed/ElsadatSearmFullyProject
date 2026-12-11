using Domain.Common;
using Domain.Entities.Commonitems;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities
{
    /// <summary>A governorate and its cities (contract M2 §1.2). Inactive = none of its cities is offered.</summary>
    [Audited(AuditAreas.Regions, ReferenceProperty = nameof(NameAr))]
    public class Governrate : ReferenceEntity
    {
        public virtual ICollection<City> Cities { get; set; } = new List<City>();
    }
}
