using Domain.Common;
using Domain.Entities.Commonitems;
using Domain.Entities.Users;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities
{
    /// <summary>A city of a governorate (contract M2 §1.2). It never moves to another governorate.</summary>
    [Audited(AuditAreas.Regions, ReferenceProperty = nameof(NameAr))]
    public class City : ReferenceEntity
    {
        [ForeignKey(nameof(Governrate))]
        public int GovernrateId { get; set; }
        public virtual Governrate Governrate { get; set; }
        //------------- ICollection From User ------------------------------
        public virtual ICollection<ApplicationUser> Users { get; set; } = [];
        //------------- ICollection From SpecialRepresentiveCity ------------------------------
        public virtual ICollection<SpecialRepresentiveCity> SpecialRepresentiveCity { get; set; } = [];
        //------------- ICollection From Previews ------------------------------
        public virtual ICollection<Previews> Previews { get; set; } = [];
    }
}
