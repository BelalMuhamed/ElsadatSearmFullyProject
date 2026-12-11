/**
 * The permission codes the screens ask about, as the backend's catalog writes them
 * (`Domain/Common/AdminPermissions.cs`). A module adds its own here when its screens are built;
 * never invent one (CLAUDE.md rule 4).
 */
export const AdminPermissions = {
  usersView: 'Admin.Users.View',
  /** Changing a user's category. */
  usersUpdate: 'Admin.Users.Update',
  /** Suspending, reactivating, ending sessions. */
  usersDelete: 'Admin.Users.Delete',
  usersExport: 'Admin.Users.Export',
  userPermissionsView: 'Admin.UserPermissions.View',
  userPermissionsUpdate: 'Admin.UserPermissions.Update',
  categoriesView: 'Admin.PermissionCategories.View',
  categoriesCreate: 'Admin.PermissionCategories.Create',
  categoriesUpdate: 'Admin.PermissionCategories.Update',
  categoriesDelete: 'Admin.PermissionCategories.Delete',
  /** Temporary passwords. */
  passwordResetsApprove: 'Admin.PasswordResets.Approve',
} as const;
