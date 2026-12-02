/** What `POST /api/auth/login` and `POST /api/auth/refresh` return (`AuthResponse`). */
export interface AuthResponse {
  /** The user's full name. */
  readonly userName: string;
  readonly userMail: string;
  readonly accessToken: string;
  readonly refreshToken: string;
  readonly role: string;
  /** Empty for the super admin, who holds every permission. */
  readonly permissions: readonly string[];
  readonly accessTokenExpiresAt: string;
  /** True while the user must change the initial password (D17): every other endpoint answers 403. */
  readonly mustChangePassword: boolean;
}

/** The signed-in user, as the screens see it. */
export interface SessionUser {
  readonly name: string;
  readonly email: string;
  readonly role: string;
  /** Holds every permission (D3 bypass). */
  readonly isSuperAdmin: boolean;
  readonly permissions: ReadonlySet<string>;
  readonly mustChangePassword: boolean;
}

/**
 * The role the backend treats as super admin until M1 (`AppRoles.Admin`, D16); M1 replaces it with
 * an `isSuperAdmin` flag from `GET /me/permissions`.
 */
export const superAdminRole = 'Admin';

/** The screen's user from a login or refresh answer. */
export function toSessionUser(response: AuthResponse): SessionUser {
  return {
    name: response.userName,
    email: response.userMail,
    role: response.role,
    isSuperAdmin: response.role === superAdminRole,
    permissions: new Set(response.permissions),
    mustChangePassword: response.mustChangePassword,
  };
}
