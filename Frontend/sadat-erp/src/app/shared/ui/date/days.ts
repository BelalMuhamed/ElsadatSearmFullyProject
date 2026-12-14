import { companyTimeZone } from '../../pipes/format.pipes';

/**
 * Calendar days as the API sends and takes them (`DateOnly`): `yyyy-MM-dd` strings, no time and no
 * time zone. The helpers work on UTC midnights so a day never moves when the browser's zone does.
 */
export type IsoDay = string;

const dayMs = 24 * 60 * 60 * 1000;
const isoPattern = /^(\d{4})-(\d{2})-(\d{2})$/;

/** Days in a week; the grid starts on Saturday, the first working day in Egypt. */
export const WEEK_DAYS = 7;
const saturday = 6;
const MONTHS = 12;
/** Any year, to read the month and day names from; 3 January of it is a Saturday. */
const sampleYear = 2026;
const aSaturday = Date.UTC(sampleYear, 0, 3);

/** The UTC midnight of a `yyyy-MM-dd` day; null when it isn't one (e.g. `2026-02-30`). */
export function parseDay(value: string | null | undefined): Date | null {
  const match = value ? isoPattern.exec(value) : null;
  if (!match) {
    return null;
  }
  const [year, month, day] = [Number(match[1]), Number(match[2]) - 1, Number(match[3])];
  const date = new Date(Date.UTC(year, month, day));
  return date.getUTCFullYear() === year && date.getUTCMonth() === month && date.getUTCDate() === day ? date : null;
}

/** The `yyyy-MM-dd` of a UTC midnight. */
export function toIsoDay(date: Date): IsoDay {
  return date.toISOString().slice(0, 10);
}

/** The day of `year`, `month` (0–11) and `day`. */
export function isoDay(year: number, month: number, day: number): IsoDay {
  return toIsoDay(new Date(Date.UTC(year, month, day)));
}

/** Today in the company's time zone (Cairo), whatever the browser's. */
export function today(now = new Date()): IsoDay {
  // `en-CA` writes dates as yyyy-MM-dd.
  return new Intl.DateTimeFormat('en-CA', { timeZone: companyTimeZone, year: 'numeric', month: '2-digit', day: '2-digit' }).format(now);
}

export function addDays(day: IsoDay, count: number): IsoDay {
  return toIsoDay(new Date(parseDay(day)!.getTime() + count * dayMs));
}

/** The same day `count` months on, or the month's last day when it is shorter (31 Mar + 1 → 30 Apr). */
export function addMonths(day: IsoDay, count: number): IsoDay {
  const date = parseDay(day)!;
  const first = new Date(Date.UTC(date.getUTCFullYear(), date.getUTCMonth() + count, 1));
  const last = daysInMonth(first.getUTCFullYear(), first.getUTCMonth());
  return isoDay(first.getUTCFullYear(), first.getUTCMonth(), Math.min(date.getUTCDate(), last));
}

/** The first day of `day`'s month. */
export function firstOfMonth(day: IsoDay): IsoDay {
  return `${day.slice(0, 7)}-01`;
}

export function daysInMonth(year: number, month: number): number {
  return new Date(Date.UTC(year, month + 1, 0)).getUTCDate();
}

/** Days from `from` to `to`, both counted (20 → 22 Mar = 3). */
export function daysBetween(from: IsoDay, to: IsoDay): number {
  return Math.round((parseDay(to)!.getTime() - parseDay(from)!.getTime()) / dayMs) + 1;
}

/** 0 for Saturday … 6 for Friday. */
export function weekdayIndex(day: IsoDay): number {
  return (parseDay(day)!.getUTCDay() - saturday + WEEK_DAYS) % WEEK_DAYS;
}

/** A month's weeks from Saturday: each a row of 7, `null` before the 1st and after the last day. */
export function monthWeeks(year: number, month: number): readonly (readonly (IsoDay | null)[])[] {
  const cells: (IsoDay | null)[] = Array.from({ length: weekdayIndex(isoDay(year, month, 1)) }, () => null);
  for (let day = 1; day <= daysInMonth(year, month); day++) {
    cells.push(isoDay(year, month, day));
  }
  while (cells.length % WEEK_DAYS) {
    cells.push(null);
  }
  return Array.from({ length: cells.length / WEEK_DAYS }, (_, week) => cells.slice(week * WEEK_DAYS, (week + 1) * WEEK_DAYS));
}

/** `day` kept between `min` and `max` (either may be missing). */
export function clampDay(day: IsoDay, min?: IsoDay | null, max?: IsoDay | null): IsoDay {
  if (min && day < min) {
    return min;
  }
  return max && day > max ? max : day;
}

const formats = new Map<string, Intl.DateTimeFormat>();

function dayFormat(locale: string, options: Intl.DateTimeFormatOptions): Intl.DateTimeFormat {
  const key = `${locale}|${JSON.stringify(options)}`;
  let format = formats.get(key);
  if (!format) {
    format = new Intl.DateTimeFormat(locale, { timeZone: 'UTC', ...options });
    formats.set(key, format);
  }
  return format;
}

/** A day in words: «٢٠ مارس ٢٠٢٦» by default; '' for no or a bad day. */
export function formatDay(
  locale: string,
  day: IsoDay | null | undefined,
  options: Intl.DateTimeFormatOptions = { day: 'numeric', month: 'long', year: 'numeric' },
): string {
  const date = parseDay(day);
  return date ? dayFormat(locale, options).format(date) : '';
}

/**
 * A run of days: «٦ أكتوبر», «٢٠–٢٢ مارس», «٣٠ مارس – ١ أبريل», with the years only when they
 * differ («٣١ ديسمبر ٢٠٢٦ – ٢ يناير ٢٠٢٧»).
 */
export function formatDayRange(locale: string, from: IsoDay, to: IsoDay): string {
  const start = parseDay(from)!;
  const end = parseDay(to)!;
  const withYear = start.getUTCFullYear() !== end.getUTCFullYear();
  const format = dayFormat(locale, { day: 'numeric', month: 'long', ...(withYear ? { year: 'numeric' } : {}) });
  return from === to ? format.format(start) : format.formatRange(start, end);
}

/** The 12 month names of the locale, January first. */
export function monthNames(locale: string): readonly string[] {
  return Array.from({ length: MONTHS }, (_, month) => dayFormat(locale, { month: 'long' }).format(new Date(Date.UTC(sampleYear, month, 1))));
}

/** The week's day names from Saturday, `narrow` (س) or `long` (السبت). */
export function weekdayNames(locale: string, width: 'narrow' | 'long'): readonly string[] {
  return Array.from({ length: WEEK_DAYS }, (_, index) => dayFormat(locale, { weekday: width }).format(new Date(aSaturday + index * dayMs)));
}
