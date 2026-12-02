import { Pipe, PipeTransform, inject } from '@angular/core';
import { LanguageService } from '../../core/i18n/language.service';

/** The company's time zone: the API sends UTC, screens show Cairo time. */
const companyTimeZone = 'Africa/Cairo';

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

/**
 * A grouped number in the user's digits: `121859 | srNumber` → «١٢١٬٨٥٩» or «121,859».
 * Impure so a digits change on the profile screen shows at once; the formatter itself is cached.
 */
@Pipe({ name: 'srNumber', pure: false })
export class SrNumberPipe implements PipeTransform {
  private readonly language = inject(LanguageService);

  /** @param maxFractionDigits decimals shown at most (default 2, trailing zeros dropped). */
  transform(value: number | null | undefined, maxFractionDigits = 2): string {
    if (value === null || value === undefined || Number.isNaN(value)) {
      return '';
    }
    return numberFormat(this.language.intlLocale(), { maximumFractionDigits: maxFractionDigits }).format(value);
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
    if (value === null || value === undefined || Number.isNaN(value)) {
      return '';
    }
    const decimals = Number.isInteger(value) ? 0 : 2;
    return numberFormat(this.language.intlLocale(), {
      minimumFractionDigits: decimals,
      maximumFractionDigits: decimals,
    }).format(value);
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

/**
 * A date or time from the API (UTC ISO string or Date) in Cairo time, the interface language
 * and the user's digits: `'2026-10-18T09:05:00Z' | srDate:'dateTime'` → «١٨ أكتوبر ٢٠٢٦، ١٢:٠٥ م».
 */
@Pipe({ name: 'srDate', pure: false })
export class SrDatePipe implements PipeTransform {
  private readonly language = inject(LanguageService);

  transform(value: string | Date | null | undefined, style: SrDateStyle = 'date'): string {
    if (value === null || value === undefined || value === '') {
      return '';
    }
    const date = value instanceof Date ? value : new Date(value);
    if (Number.isNaN(date.getTime())) {
      return '';
    }
    return dateFormat(this.language.intlLocale(), dateStyles[style]).format(date);
  }
}
