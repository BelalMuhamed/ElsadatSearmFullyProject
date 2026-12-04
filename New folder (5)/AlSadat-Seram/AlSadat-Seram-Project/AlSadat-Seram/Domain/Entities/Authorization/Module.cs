using Domain.Common;

namespace Domain.Entities.Authorization
{
    /// <summary>
    /// A module of the permission catalog (contract M1 §1.2). Written only by the seed from
    /// <c>PermissionCatalog</c>; fixed for the whole system (D71).
    /// </summary>
    public class Module : ILocalizedName
    {
        public int Id { get; set; }

        /// <summary>Immutable identity, e.g. "HR", "Admin". Never rename after seeding.</summary>
        public string Code { get; set; } = string.Empty;

        /// <inheritdoc />
        public string NameAr { get; set; } = string.Empty;

        /// <inheritdoc />
        public string? NameEn { get; set; }

        /// <summary>Order of the module in the matrix.</summary>
        public int SortOrder { get; set; }

        public virtual ICollection<PermissionScreen> Screens { get; set; } = new List<PermissionScreen>();
    }
}
