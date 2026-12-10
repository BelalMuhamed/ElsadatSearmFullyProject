/** What kind of account it is. */
export type UserType = 'Employee' | 'Representative' | 'Customer' | 'Plumber';

/** Who signed in (`AuthResponse.user`). */
export interface AuthUser {
  readonly id: string;
  readonly fullName: string;
  readonly userName: string | null;
  readonly userType: UserType;
  /** Holds every permission (D73). */
  readonly isSuperAdmin: boolean;
  readonly language: string;
}

/**
 * What `POST /api/auth/login` and `POST /api/auth/refresh` return (contract M1 §2.1). The web's refresh
 * token is in an HttpOnly cookie the page never sees (D50 b); there are no permissions here (D3).
 */
export interface AuthResponse {
  readonly accessToken: string;
  readonly accessTokenExpiresAt: string;
  /** Apps only; always null for the web. */
  readonly refreshToken: string | null;
  /** True while the user must change the initial password (D17): every other endpoint answers 403. */
  readonly mustChangePassword: boolean;
  readonly user: AuthUser;
}

/** `GET /api/me/permissions`: what the user may do, read after sign-in and after every refresh. */
export interface MyPermissions {
  readonly isSuperAdmin: boolean;
  readonly mustChangePassword: boolean;
  /** Empty for the super admin, who holds every permission. */
  readonly permissions: readonly string[];
}

/** The signed-in user, as the screens see it. */
export interface SessionUser {
  readonly id: string;
  readonly name: string;
  /** The login name, shown under the name in the sidebar. */
  readonly userName: string | null;
  /** Holds every permission (D3 bypass). */
  readonly isSuperAdmin: boolean;
  readonly permissions: ReadonlySet<string>;
  readonly mustChangePassword: boolean;
}

/** The screen's user from a sign-in answer and the user's permissions. */
export function toSessionUser(user: AuthUser, access: MyPermissions): SessionUser {
  return {
    id: user.id,
    name: user.fullName,
    userName: user.userName,
    isSuperAdmin: access.isSuperAdmin,
    permissions: new Set(access.permissions),
    mustChangePassword: access.mustChangePassword,
  };
}
