import { LOCALE_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { LanguageService } from './language.service';

describe('LanguageService', () => {
  beforeEach(() => localStorage.clear());

  const create = (locale: string) => {
    TestBed.configureTestingModule({ providers: [{ provide: LOCALE_ID, useValue: locale }] });
    return TestBed.inject(LanguageService);
  };

  it('Arabic build: right to left, Arabic-Indic digits by default', () => {
    const service = create('ar');
    expect(service.language).toBe('ar');
    expect(service.isRtl).toBe(true);
    expect(service.acceptLanguage).toBe('ar');
    expect(service.intlLocale()).toBe('ar-EG-u-nu-arab');
  });

  it('Arabic build: Latin digits when chosen, and remembered', () => {
    const service = create('ar');
    service.setDigits('latn');
    expect(service.intlLocale()).toBe('ar-EG-u-nu-latn');
    expect(localStorage.getItem('sr.digits')).toBe('latn');
  });

  it('English build: left to right, always Latin digits', () => {
    localStorage.setItem('sr.digits', 'arab');
    const service = create('en');
    expect(service.isRtl).toBe(false);
    expect(service.intlLocale()).toBe('en-GB-u-nu-latn');
  });

  it.each([
    ['https://erp.example/ar/sales/invoices?status=draft#top', 'https://erp.example/en/sales/invoices?status=draft#top'],
    ['https://erp.example/ar/', 'https://erp.example/en/'],
    ['https://erp.example/ar', 'https://erp.example/en/'],
    ['http://localhost:4200/dev/tokens', 'http://localhost:4200/en/dev/tokens'],
  ])('switching keeps the page: %s', (from, to) => {
    expect(LanguageService.urlFor(from, 'ar', 'en')).toBe(to);
  });

  it('moves to the account language only from a page under its own segment, so it can never loop', () => {
    const service = create('ar');
    const switchTo = vi.spyOn(service, 'switchTo').mockImplementation(() => undefined);
    const before = location.pathname;
    try {
      history.replaceState(null, '', '/sales/invoices'); // the dev server
      service.adopt('en');
      history.replaceState(null, '', '/en/sales'); // the wrong build answered
      service.adopt('en');
      expect(switchTo).not.toHaveBeenCalled();
      history.replaceState(null, '', '/ar/sales');
      service.adopt('en');
      expect(switchTo).toHaveBeenCalledExactlyOnceWith('en');
    } finally {
      history.replaceState(null, '', before);
    }
  });
});
