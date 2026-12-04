namespace Domain.Entities.Authorization
{
    /// <summary>
    /// A permission held by a category (contract M1 §1.4). PK (<see cref="CategoryId"/>,
    /// <see cref="PermissionId"/>). Not audited row by row: a category change is one
    /// <c>IAuditTrail</c> event («added 4, removed 2» with the codes).
    /// </summary>
    public class CategoryPermission
    {
        public int CategoryId { get; set; }
        public virtual PermissionCategory Category { get; set; } = null!;

        public int PermissionId { get; set; }
        public virtual Permission Permission { get; set; } = null!;
    }
}
