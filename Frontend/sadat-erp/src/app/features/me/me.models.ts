import { UserType } from '../../core/auth/auth.models';

/** `GET /api/me` (contract M1 §2.2). */
export interface MyProfile {
  readonly id: string;
  readonly fullName: string;
  readonly userName: string | null;
  readonly phoneNumber: string | null;
  readonly email: string | null;
  readonly userType: UserType;
  /** The permission category in the interface language; null for none. */
  readonly categoryName: string | null;
  readonly isSuperAdmin: boolean;
  /** The employee's department; null for other user types. */
  readonly department: string | null;
  /** UTC. */
  readonly lastLoginAt: string | null;
}

/** `PUT /api/me`. */
export interface MyProfileUpdate {
  readonly userName: string;
  readonly phoneNumber: string;
  readonly email: string;
  /** Needed only when the username or the phone changes (D85). */
  readonly currentPassword?: string;
}

/** What `PUT /api/me` answers. */
export interface MyProfileUpdated {
  /** The username or phone changed: every session ended, this one too. */
  readonly signedOut: boolean;
}

/** The backend's `NotificationType` (numbers in JSON). */
export const NotificationType = {
  approvalRequested: 1,
  approvalDecided: 2,
  permissionsChanged: 3,
  stockLow: 4,
  invoiceConfirmed: 5,
  exportReady: 6,
  message: 7,
  offer: 8,
  inspection: 9,
  stockTransferReceived: 10,
  stockCountReady: 11,
  purchaseReceived: 12,
} as const;
export type NotificationType = (typeof NotificationType)[keyof typeof NotificationType];

/** One row of `GET /api/notifications/preferences`. */
export interface NotificationPreference {
  readonly type: NotificationType;
  readonly enabled: boolean;
  readonly canMute: boolean;
}
