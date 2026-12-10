import { LOCALE_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { LanguageService } from '../../core/i18n/language.service';
import { SrDatePipe, SrMoneyPipe, SrNumberPipe, formatWhen } from './format.pipes';

describe('format pipes', () => {
  beforeEach(() => localStorage.clear());

  const pipes = (locale: string) => {
    TestBed.configureTestingModule({
      providers: [{ provide: LOCALE_ID, useValue: locale }, SrNumberPipe, SrMoneyPipe, SrDatePipe],
    });
    return {
      language: TestBed.inject(LanguageService),
      number: TestBed.inject(SrNumberPipe),
      money: TestBed.inject(SrMoneyPipe),
      date: TestBed.inject(SrDatePipe),
    };
  };

  it('Arabic: Arabic-Indic digits with Arabic separators', () => {
    const { number, money } = pipes('ar');
    expect(number.transform(121859)).toBe('١٢١٬٨٥٩'); // INV-1040 net (screen 19)
    expect(money.transform(1450.5)).toBe('١٬٤٥٠٫٥٠');
    expect(money.transform(58000)).toBe('٥٨٬٠٠٠');
  });

  it('Arabic with Latin digits follows the change at once', () => {
    const { number, language } = pipes('ar');
    language.setDigits('latn');
    expect(number.transform(121859)).toBe('121,859');
  });

  it('English: Latin digits', () => {
    expect(pipes('en').number.transform(1164)).toBe('1,164');
  });

  it('says today and yesterday by the Cairo day, not the UTC one', () => {
    const now = new Date('2026-12-10T22:30:00Z'); // half past midnight on the 11th in Cairo
    expect(formatWhen('ar-EG', '2026-12-10T22:05:00Z', now)).toContain('النهارده');
    expect(formatWhen('ar-EG', '2026-12-10T21:00:00Z', now)).toContain('امبارح');
    expect(formatWhen('ar-EG', '2026-12-08T09:00:00Z', now)).not.toMatch(/النهارده|امبارح/);
    expect(formatWhen('ar-EG', null, now)).toBe('');
  });

  it('dates are shown in Cairo time', () => {
    const { date } = pipes('ar');
    expect(date.transform('2026-10-18T09:05:00Z', 'date')).toBe('١٨ أكتوبر ٢٠٢٦');
    expect(date.transform('2026-10-18T21:30:00Z', 'short')).toBe('١٩ أكتوبر'); // past midnight in Cairo
    expect(date.transform('2026-10-18T09:05:00Z', 'time')).toContain('١٢:٠٥');
  });

  it('empty or invalid values give an empty string', () => {
    const { number, date } = pipes('ar');
    expect(number.transform(null)).toBe('');
    expect(number.transform(Number.NaN)).toBe('');
    expect(date.transform('not a date')).toBe('');
    expect(date.transform(undefined)).toBe('');
  });
});
