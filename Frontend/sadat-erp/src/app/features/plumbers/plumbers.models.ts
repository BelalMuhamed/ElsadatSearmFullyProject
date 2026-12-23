/** A row of the plumbers list (`GET /api/plumbers`, contract M5 §2.3). */
export interface PlumberListItem {
  readonly id: number;
  readonly name: string;
  readonly phone: string;
  readonly specialty: string | null;
  readonly cityName: string | null;
  readonly points: number;
  readonly hasAccount: boolean;
  readonly isActive: boolean;
}

/** `GET /api/plumbers/{id}` (screen 46, its basic part). */
export interface PlumberDetails {
  readonly id: number;
  readonly name: string;
  readonly phone: string;
  readonly governorateId: number | null;
  readonly governorateName: string | null;
  readonly cityId: number | null;
  readonly cityName: string | null;
  readonly address: string | null;
  readonly specialty: string | null;
  readonly licenseNumber: string | null;
  readonly points: number;
  readonly hasAccount: boolean;
  /** Whether «اعمله حساب» would work now, and why not. */
  readonly canCreateAccount: boolean;
  readonly createAccountBlockedReason: string | null;
  readonly isActive: boolean;
  readonly createdAt: string;
  readonly createdBy: string | null;
}

/** What `POST` and `PUT /api/plumbers` take. */
export interface SavePlumber {
  readonly name: string;
  readonly phone: string;
  readonly cityId: number | null;
  readonly address: string | null;
  readonly specialty: string | null;
  readonly licenseNumber: string | null;
}

/** The plumber who already has a phone. */
export interface PlumberPhoneOwner {
  readonly name: string;
  readonly plumberId: number;
}

/** What happened to one plumber of `POST /api/plumbers/accounts` (D163). */
export interface PlumberAccountResult {
  readonly id: number;
  readonly name: string | null;
  readonly succeeded: boolean;
  readonly code: string | null;
  readonly message: string | null;
}

/** The most plumbers one accounts request takes (`CreatePlumberAccountsRequest`). */
export const MAX_ACCOUNTS = 500;

/** Server answers shown under their field instead of on top. */
export const PlumberErrors = {
  phoneTaken: 'Plumber.PhoneTaken',
  /** They have a login, and another account has the new number. */
  phoneInUse: 'Party.PhoneInUse',
  phoneInvalid: 'Party.InvalidPhone',
  licenseTaken: 'Plumber.LicenseTaken',
} as const;
