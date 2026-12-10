import { DOCUMENT, Injectable, inject } from '@angular/core';

/**
 * The look-and-feel choices kept in the browser (theme, language, digits): what shows before sign-in,
 * and at startup until the account's settings arrive (`PreferencesService`). Storage can be unavailable (private mode, blocked): reads then give
 * null and writes are skipped, so the app falls back to its defaults instead of failing.
 */
@Injectable({ providedIn: 'root' })
export class PreferenceStore {
  private static readonly prefix = 'sr.';
  private readonly storage = inject(DOCUMENT).defaultView?.localStorage ?? null;

  /** The stored value for `key`, or null when missing or storage is unavailable. */
  read(key: string): string | null {
    try {
      return this.storage?.getItem(PreferenceStore.prefix + key) ?? null;
    } catch {
      return null;
    }
  }

  /** Stores `value` under `key`; does nothing when storage is unavailable. */
  write(key: string, value: string): void {
    try {
      this.storage?.setItem(PreferenceStore.prefix + key, value);
    } catch {
      // Storage full or blocked: the choice lasts for this page only.
    }
  }
}
