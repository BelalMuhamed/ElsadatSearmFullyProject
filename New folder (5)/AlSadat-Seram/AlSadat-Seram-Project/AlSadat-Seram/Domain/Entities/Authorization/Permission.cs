using Domain.Enums;

namespace Domain.Entities.Authorization
{
    /// <summary>
    /// A filled cell of the permission matrix: an action on a screen (contract M1 §1.2). Written
    /// only by the seed from <c>PermissionCatalog</c>; fixed for the whole system (D71). Its name is
    /// the screen's name + the action's name, shown by the frontend.
    /// </summary>
    public class Permission
    {
        /// <summary>Longest code: a screen code + "." + the longest action name.</summary>
        public const int CodeMaxLength = PermissionScreen.CodeMaxLength + 20;

        public int Id { get; set; }

        /// <summary>Immutable identity, <c>{Screen.Code}.{Action}</c> (e.g. <c>Sales.Invoices.Confirm</c>).
        /// This is what <c>[Authorize(Policy = ...)]</c> references. Never rename.</summary>
        public string Code { get; set; } = string.Empty;

        public int ScreenId { get; set; }
        public virtual PermissionScreen Screen { get; set; } = null!;

        /// <summary>The matrix column; unique per screen.</summary>
        public PermissionAction Action { get; set; }

        /// <summary>Shown with ▲ on screens 12 and 13.</summary>
        public bool IsSensitive { get; set; }

        /// <summary>Held by every user who is not a super admin; can't be revoked and isn't a
        /// tickable cell.</summary>
        public bool IsBaseline { get; set; }

        public virtual ICollection<UserPermission> UserPermissions { get; set; } = new List<UserPermission>();
    }
}
