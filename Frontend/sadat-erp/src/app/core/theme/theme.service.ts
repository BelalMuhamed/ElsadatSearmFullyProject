import { DOCUMENT, Injectable, computed, effect, inject, signal } from '@angular/core';
import { PreferenceStore } from '../storage/preference-store';

/** What the user picked on the profile screen: «داكن», «فاتح» or «حسب الجهاز». */
export type ThemePreference = 'dark' | 'light' | 'system';

/** The theme actually applied. */
export type Theme = 'dark' | 'light';

const storageKey = 'theme';
const darkQuery = '(prefers-color-scheme: dark)';
const preferences: readonly ThemePreference[] = ['dark', 'light', 'system'];

/**
 * Applies the dark or light design tokens by setting `data-theme` on `<html>` (FE-S1).
 * Dark is the default; «حسب الجهاز» follows the operating system and updates live when it changes.
 */
@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly store = inject(PreferenceStore);
  private readonly root = inject(DOCUMENT).documentElement;
  private readonly media = inject(DOCUMENT).defaultView?.matchMedia?.(darkQuery) ?? null;
  private readonly systemDark = signal(this.media?.matches ?? true);

  /** The user's choice. */
  readonly preference = signal<ThemePreference>(this.storedPreference());

  /** The theme in effect after resolving «حسب الجهاز». */
  readonly theme = computed<Theme>(() => {
    const preference = this.preference();
    if (preference === 'system') {
      return this.systemDark() ? 'dark' : 'light';
    }
    return preference;
  });

  constructor() {
    this.media?.addEventListener('change', (event) => this.systemDark.set(event.matches));
    this.apply(this.theme());
    effect(() => this.apply(this.theme()));
  }

  /** Changes and remembers the choice. */
  set(preference: ThemePreference): void {
    this.preference.set(preference);
    this.store.write(storageKey, preference);
  }

  private apply(theme: Theme): void {
    this.root.dataset['theme'] = theme;
  }

  private storedPreference(): ThemePreference {
    const stored = this.store.read(storageKey);
    return preferences.find((p) => p === stored) ?? 'dark';
  }
}
