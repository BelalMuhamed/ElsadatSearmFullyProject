import { Names } from '../../shared/forms/names';
import { IsoDay } from '../../shared/ui';

/** A leave type (`GET /api/leave-types`, contract M2 §2.3). */
export interface LeaveType {
  readonly id: number;
  /** In the interface language. */
  readonly name: string;
  readonly nameAr: string;
  readonly nameEn: string | null;
  /** Days a year; null = «مفتوح» (no limit). */
  readonly annualDays: number | null;
  readonly isPaid: boolean;
  /** False = not offered for new requests. */
  readonly isActive: boolean;
  /** False = an employee has a balance or a request of it: it can only be stopped. */
  readonly canDelete: boolean;
}

/** What `POST`/`PUT /api/leave-types` take. */
export interface LeaveTypeRequest extends Names {
  readonly annualDays: number | null;
  readonly isPaid: boolean;
}

/** A public holiday: one day or a run of days (D98). */
export interface Holiday {
  readonly id: number;
  readonly name: string;
  readonly nameAr: string;
  readonly nameEn: string | null;
  readonly fromDate: IsoDay;
  readonly toDate: IsoDay;
  readonly days: number;
}

/** `GET /api/holidays?year=`: every holiday with a day in the year, earliest first. */
export interface HolidayYear {
  readonly year: number;
  readonly items: readonly Holiday[];
}

/** What `POST`/`PUT /api/holidays` take; no `toDate` = one day. */
export interface HolidayRequest extends Names {
  readonly fromDate: IsoDay;
  readonly toDate: IsoDay | null;
}

/** The server's limits (`LeaveType.MinAnnualDays`…, `PublicHoliday.MaxDays`, `HolidaysController`). */
export const LeaveLimits = {
  minAnnualDays: 1,
  maxAnnualDays: 365,
  maxHolidayDays: 30,
  minYear: 2000,
  maxYear: 2100,
} as const;

/** Server answers shown under a field instead of in a toast. */
export const LeaveErrors = {
  leaveTypeNameTaken: 'LeaveType.NameTaken',
  holidayDuplicate: 'Holiday.Duplicate',
} as const;
