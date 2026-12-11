import { UserType } from '../../core/auth/auth.models';
import { PermissionSet, sameSet } from '../../shared/permissions/permission-set';

/** Where a held (or removed) permission comes from. */
export type PermissionSource = 'Category' | 'Granted' | 'Revoked' | 'Baseline';

export interface UserPermissionCell {
  readonly permissionId: number;
  readonly source: PermissionSource;
}

/** `GET /api/users/{id}/permissions` (contract M1 §2.3). */
export interface UserPermissions {
  readonly user: {
    readonly id: string;
    readonly fullName: string;
    readonly userType: UserType;
    /** The username for an employee, the phone for the rest. */
    readonly login: string | null;
    readonly isSuperAdmin: boolean;
    /** The employee's department; null for other user types. */
    readonly department: string | null;
  };
  readonly category: { readonly id: number; readonly name: string; readonly permissionCount: number } | null;
  readonly summary: { readonly fromCategory: number };
  /** Only what the user holds, or had removed. */
  readonly cells: readonly UserPermissionCell[];
  /** The permissions I may change for this user (D65). */
  readonly editable: readonly number[];
  /** The user's version; a save with an old one is refused (409). */
  readonly rowVersion: string;
  /** A waiting «نسيت كلمة المرور» request. */
  readonly pendingPasswordReset: { readonly requestId: number; readonly requestedAt: string } | null;
}

/** `PUT /api/users/{id}/permissions`: all the user's exceptions, replacing the saved ones. */
export interface UserPermissionsUpdate {
  readonly grants: readonly number[];
  readonly revokes: readonly number[];
  readonly rowVersion: string;
}

/** One change in a history entry; `Granted` and `Revoked` hold permission codes with commas between. */
export interface PermissionHistoryChange {
  readonly field: string;
  readonly old: string | null;
  readonly new: string | null;
}

/** One row of `GET /api/users/{id}/permissions/history`. */
export interface PermissionHistoryItem {
  readonly id: number;
  /** UTC. */
  readonly at: string;
  readonly by: string | null;
  readonly text: string;
  readonly changes: readonly PermissionHistoryChange[];
  readonly note: string | null;
}

/** A user's exceptions as they are on the screen, saved or not. */
export interface PermissionDraft {
  readonly grants: PermissionSet;
  readonly revokes: PermissionSet;
}

/** The exceptions as they were saved. */
export function savedDraft(data: UserPermissions | null): PermissionDraft {
  const ids = (source: PermissionSource) => new Set((data?.cells ?? []).filter((cell) => cell.source === source).map((cell) => cell.permissionId));
  return { grants: ids('Granted'), revokes: ids('Revoked') };
}

export function sameDraft(a: PermissionDraft, b: PermissionDraft): boolean {
  return sameSet(a.grants, b.grants) && sameSet(a.revokes, b.revokes);
}
