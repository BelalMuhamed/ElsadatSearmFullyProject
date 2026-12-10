import { DOCUMENT, Injectable, LOCALE_ID, computed, inject, signal } from '@angular/core';
import { PreferenceStore } from '../storage/preference-store';

/** The two interface languages. Arabic is the source language (D48). */
export type Language = 'ar' | 'en';

/** How numbers are written: Arabic-Indic (٠١٢٣) or Latin (0123) — the profile screen's «الأرقام». */
export type Digits = 'arab' | 'latn';

const digitsKey = 'digits';
const languageKey = 'lang';

/**
 * The interface language and number style (FE-S1, D48). Each language is its own build served
 * under `/ar/` or `/en/`, so the language comes from the build (`LOCALE_ID`) and switching it
 * loads the other build at the same path. Digits can change live: Arabic defaults to Arabic-Indic,
 * English always uses Latin digits.
 */
@Injectable({ providedIn: 'root' })
export class LanguageService {
  private readonly store = inject(PreferenceStore);
  private readonly document = inject(DOCUMENT);

  /** The language of this build. */
  readonly language: Language = inject(LOCALE_ID).startsWith('en') ? 'en' : 'ar';

  /** True for Arabic. */
  readonly isRtl = this.language === 'ar';

  /** The value the API client sends as `Accept-Language` (the backend localizes messages with it). */
  readonly acceptLanguage = this.language;

  private readonly digitsChoice = signal<Digits>(this.storedDigits());

  /** The user's number style, whatever the interface language. */
  readonly digitsPreference = this.digitsChoice.asReadonly();

  /** The digits in effect. */
  readonly digits = computed<Digits>(() => (this.language === 'en' ? 'latn' : this.digitsChoice()));

  /** The `Intl` locale for numbers and dates, e.g. `ar-EG-u-nu-arab` or `en-GB-u-nu-latn`. */
  readonly intlLocale = computed(() => `${this.language === 'ar' ? 'ar-EG' : 'en-GB'}-u-nu-${this.digits()}`);

  /**
   * True when the other language's build is reachable: the page is served under this build's own
   * segment (`/ar/…`). The dev server has one build and no segment, so there is nothing to switch to.
   */
  get canSwitch(): boolean {
    const path = this.document.defaultView?.location.pathname ?? '';
    return path === `/${this.language}` || path.startsWith(`/${this.language}/`);
  }

  /** Why `language` can't be picked here, for its button; empty = it can. */
  lockReason(language: Language): string {
    return language === this.language || this.canSwitch ? '' : $localize`:@@language.oneOnly:النسخة دي شغالة بلغة واحدة بس.`;
  }

  /** Changes and remembers the number style (Arabic interface only). */
  setDigits(digits: Digits): void {
    this.digitsChoice.set(digits);
    this.store.write(digitsKey, digits);
  }

  /**
   * Remembers the language and loads its build at the same page; does nothing for the current one,
   * or when there is no other build here (`canSwitch`).
   */
  switchTo(language: Language): void {
    if (language === this.language || !this.canSwitch) {
      return;
    }
    this.store.write(languageKey, language);
    const location = this.document.defaultView?.location;
    if (location) {
      location.assign(LanguageService.urlFor(location.href, this.language, language));
    }
  }

  /**
   * Moves to the account's language after sign-in (D48). Only from a page served under this build's
   * own segment (`/ar/…`): on the dev server there is one build and no segment, so moving would load
   * the same build again, forever.
   */
  adopt(language: Language): void {
    if (this.canSwitch) {
      this.switchTo(language);
    }
  }

  /**
   * The same page in the other build: `/ar/sales/invoices?x=1` → `/en/sales/invoices?x=1`.
   * A URL without a language segment (dev server) gets the target language prepended.
   */
  static urlFor(href: string, from: Language, to: Language): string {
    const url = new URL(href);
    const prefix = `/${from}/`;
    url.pathname = url.pathname === `/${from}` || url.pathname.startsWith(prefix)
      ? `/${to}/${url.pathname.slice(prefix.length)}`
      : `/${to}${url.pathname}`;
    return url.toString();
  }

  private storedDigits(): Digits {
    return this.store.read(digitsKey) === 'latn' ? 'latn' : 'arab';
  }
}
