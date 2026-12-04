using Domain.Common;

namespace Domain.Entities.Authorization
{
    /// <summary>
    /// A row of the permission matrix (contract M1 §1.2): one screen of a module. Written only by
    /// the seed from <c>PermissionCatalog</c>; fixed for the whole system (D71).
    /// </summary>
    public class PermissionScreen : ILocalizedName
    {
        /// <summary>Longest screen code.</summary>
        public const int CodeMaxLength = 100;

        public int Id { get; set; }

        /// <summary>Immutable identity, <c>Module.Screen</c> (e.g. <c>Admin.Users</c>).</summary>
        public string Code { get; set; } = string.Empty;

        public int ModuleId { get; set; }
        public virtual Module Module { get; set; } = null!;

        /// <inheritdoc />
        public string NameAr { get; set; } = string.Empty;

        /// <inheritdoc />
        public string? NameEn { get; set; }

        /// <summary>Order inside its module.</summary>
        public int SortOrder { get; set; }

        public virtual ICollection<Permission> Permissions { get; set; } = new List<Permission>();
    }
}
