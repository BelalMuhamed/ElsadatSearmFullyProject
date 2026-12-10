import { PagedResult } from '../../core/api/api.models';
import { UserType } from '../../core/auth/auth.models';

export type UserStatus = 'Active' | 'Suspended';

/** One row of `GET /api/users` (contract M1 §2.3). */
export interface UserListItem {
  readonly id: string;
  readonly fullName: string;
  /** The username for an employee, the phone for the rest. */
  readonly login: string | null;
  readonly userType: UserType;
  readonly isSuperAdmin: boolean;
  readonly category: { readonly id: number; readonly name: string } | null;
  /** How many exceptions to the category. */
  readonly overrideCount: number;
  readonly status: UserStatus;
  readonly suspendedReason: string | null;
  /** Deleted by the old employee/representative screens: shown suspended, can't come back from here (D77). */
  readonly deleted: boolean;
  /** UTC; null = never. */
  readonly lastLoginAt: string | null;
  readonly lastLoginClient: 'Web' | 'App' | null;
  /** A «نسيت كلمة المرور» request is waiting. */
  readonly pendingPasswordReset: boolean;
}

/** `GET /api/users`: the page, and how many users each tab has with the other filters. */
export interface UserListPage extends PagedResult<UserListItem> {
  readonly typeCounts: Readonly<Partial<Record<UserType | 'all', number>>>;
}

/** A row of `GET /api/permission-categories`. */
export interface PermissionCategoryItem {
  readonly id: number;
  readonly name: string;
  readonly permissionCount: number;
}

/** What the account actions need to know about a user. */
export interface UserRef {
  readonly id: string;
  readonly fullName: string;
}
