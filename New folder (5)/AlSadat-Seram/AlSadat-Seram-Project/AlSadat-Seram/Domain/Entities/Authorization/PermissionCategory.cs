using Domain.Common;
using Domain.Entities.Commonitems;

namespace Domain.Entities.Authorization
{
    /// <summary>
    /// A permission template a user is put on (contract M1 §1.4): «محاسب مبيعات» holds 34 codes,
    /// and everyone on it gets them. The 7 categories made from the old roles have the ids of
    /// <c>SeedPermissionCategory</c>; after that they are ordinary categories.
    /// </summary>
    [Audited(AuditAreas.PermissionCategories, ReferenceProperty = nameof(NameAr))]
    public class PermissionCategory : BaseEntity, IAuditedEntity, ILocalizedName
    {
        /// <summary>Longest description.</summary>
        public const int DescriptionMaxLength = 300;

        /// <inheritdoc />
        public string NameAr { get; set; } = string.Empty;

        /// <inheritdoc />
        public string? NameEn { get; set; }

        /// <summary>What people on it do, e.g. «بيعمل الفواتير والسندات ويتابع أرصدة العملاء».</summary>
        public string? Description { get; set; }

        public virtual ICollection<CategoryPermission> Permissions { get; set; } = new List<CategoryPermission>();

        /// <inheritdoc />
        public string? CreatedBy { get; set; }

        /// <inheritdoc />
        public DateTime CreatedAt { get; set; }

        /// <inheritdoc />
        public string? UpdatedBy { get; set; }

        /// <inheritdoc />
        public DateTime? UpdatedAt { get; set; }

        /// <summary>Two edits at the same moment: the second save fails with 409 (D33).</summary>
        [System.ComponentModel.DataAnnotations.Timestamp]
        public byte[] RowVersion { get; set; } = [];
    }
}
