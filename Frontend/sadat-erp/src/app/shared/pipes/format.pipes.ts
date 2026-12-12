import { Pipe, PipeTransform, inject } from '@angular/core';
import { LanguageService } from '../../core/i18n/language.service';

/** The company's time zone: the API sends UTC, screens show Cairo time. */
export const companyTimeZone = 'Africa/Cairo';

/** Formatters are costly to build: one per (locale, options), reused by every pipe instance. */
const cache = new Map<string, Intl.NumberFormat | Intl.DateTimeFormat>();

function numberFormat(locale: string, options: Intl.NumberFormatOptions): Intl.NumberFormat {
  const key = `n|${locale}|${JSON.stringify(options)}`;
  let format = cache.get(key) as Intl.NumberFormat | undefined;
  if (!format) {
    format = new Intl.NumberFormat(locale, options);
    cache.set(key, format);
  }
  return format;
}

function dateFormat(locale: string, options: Intl.DateTimeFormatOptions): Intl.DateTimeFormat {
  const key = `d|${locale}|${JSON.stringify(options)}`;
  let format = cache.get(key) as Intl.DateTimeFormat | undefined;
  if (!format) {
    format = new Intl.DateTimeFormat(locale, { timeZone: companyTimeZone, ...options });
    cache.set(key, format);
  }
  return format;
}

/** `value` grouped in `locale`'s digits, at most `maxFractionDigits` decimals; '' for no value. */
export function formatNumber(locale: string, value: number | null | undefined, maxFractionDigits = 2): string {
  if (value === null || value === undefined || Number.isNaN(value)) {
    return '';
  }
  return numberFormat(locale, { maximumFractionDigits: maxFractionDigits }).format(value);
}

/** A money amount without the currency word: no decimals when whole, two otherwise; '' for no value. */
export function formatMoney(locale: string, value: number | null | undefined): string {
  if (value === null || value === undefined || Number.isNaN(value)) {
    return '';
  }
  const decimals = Number.isInteger(value) ? 0 : 2;
  return numberFormat(locale, { minimumFractionDigits: decimals, maximumFractionDigits: decimals }).format(value);
}

/**
 * A grouped number in the user's digits: `121859 | srNumber` → «١٢١٬٨٥٩» or «121,859».
 * Impure so a digits change on the profile screen shows at once; the formatter itself is cached.
 */
@Pipe({ name: 'srNumber', pure: false })
export class SrNumberPipe implements PipeTransform {
  private readonly language = inject(LanguageService);

  /** @param maxFractionDigits decimals shown at most (default 2, trailing zeros dropped). */
  transform(value: number | null | undefined, maxFractionDigits = 2): string {
    return formatNumber(this.language.intlLocale(), value, maxFractionDigits);
  }
}

/**
 * A money amount in pounds without the currency word (screens print «ج.م» next to it):
 * whole amounts have no decimals, others two — `1450.5 | srMoney` → «١٬٤٥٠٫٥٠».
 */
@Pipe({ name: 'srMoney', pure: false })
export class SrMoneyPipe implements PipeTransform {
  private readonly language = inject(LanguageService);

  transform(value: number | null | undefined): string {
    return formatMoney(this.language.intlLocale(), value);
  }
}

/** The date styles used on screens. */
export type SrDateStyle = 'date' | 'short' | 'dateTime' | 'time';

const dateStyles: Record<SrDateStyle, Intl.DateTimeFormatOptions> = {
  date: { day: 'numeric', month: 'long', year: 'numeric' }, // ١٨ أكتوبر ٢٠٢٦
  short: { day: 'numeric', month: 'long' }, // ١٨ أكتوبر
  dateTime: { day: 'numeric', month: 'long', year: 'numeric', hour: 'numeric', minute: '2-digit' },
  time: { hour: 'numeric', minute: '2-digit' }, // ١١:٤٠ ص
};

/** A date from the API (UTC ISO string or Date) in Cairo time and `locale`; '' for no or a bad value. */
export function formatDate(locale: string, value: string | Date | null | undefined, style: SrDateStyle = 'date'): string {
  if (value === null || value === undefined || value === '') {
    return '';
  }
  const date = value instanceof Date ? value : new Date(value);
  if (Number.isNaN(date.getTime())) {
    return '';
  }
  return dateFormat(locale, dateStyles[style]).format(date);
}

const dayMs = 24 * 60 * 60 * 1000;

/** When something happened, the way people say it: «النهارده ٩:٠٢ ص», «امبارح ٥:١٠ م», else the date; '' for no value. */
export function formatWhen(locale: string, value: string | Date | null | undefined, now = new Date()): string {
  const day = formatDate(locale, value);
  if (!day) {
    return '';
  }
  const time = formatDate(locale, value, 'time');
  if (day === formatDate(locale, now)) {
    return $localize`:@@when.today:النهارده ${time}:time:`;
  }
  if (day === formatDate(locale, new Date(now.getTime() - dayMs))) {
    return $localize`:@@when.yesterday:امبارح ${time}:time:`;
  }
  return day;
}

/** `formatWhen` in a template: `row.lastLoginAt | srWhen`. */
@Pipe({ name: 'srWhen', pure: false })
export class SrWhenPipe implements PipeTransform {
  private readonly language = inject(LanguageService);

  transform(value: string | Date | null | undefined): string {
    return formatWhen(this.language.intlLocale(), value);
  }
}

/**
 * A date or time from the API (UTC ISO string or Date) in Cairo time, the interface language
 * and the user's digits: `'2026-10-18T09:05:00Z' | srDate:'dateTime'` → «١٨ أكتوبر ٢٠٢٦، ١٢:٠٥ م».
 */
@Pipe({ name: 'srDate', pure: false })
export class SrDatePipe implements PipeTransform {
  private readonly language = inject(LanguageService);

  transform(value: string | Date | null | undefined, style: SrDateStyle = 'date'): string {
    return formatDate(this.language.intlLocale(), value, style);
  }
}
