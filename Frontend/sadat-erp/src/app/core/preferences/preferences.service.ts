import { Injectable, computed, effect, inject, signal, untracked } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { ApiClient } from '../api/api-client';
import { AuthService } from '../auth/auth.service';
import { Digits, Language, LanguageService } from '../i18n/language.service';
import { ThemePreference, ThemeService } from '../theme/theme.service';
import { AccountDigits, AccountTheme, MyPreferences, PreferenceChoices } from './preferences.models';

const preferencesApi = 'me/preferences';

const toTheme: Record<AccountTheme, ThemePreference> = { Dark: 'dark', Light: 'light', System: 'system' };
const fromTheme: Record<ThemePreference, AccountTheme> = { dark: 'Dark', light: 'Light', system: 'System' };
const toDigits: Record<AccountDigits, Digits> = { Arabic: 'arab', Latin: 'latn' };
const fromDigits: Record<Digits, AccountDigits> = { arab: 'Arabic', latn: 'Latin' };

/**
 * The account's look-and-feel settings (M1-S5, contract M1 §1.5), the same on every device. After
 * sign-in they win over this device's choices — unless the user never saved any (D83), then the
 * device's stay until the first save, which stores all of them.
 */
@Injectable({ providedIn: 'root' })
export class PreferencesService {
  private readonly api = inject(ApiClient);
  private readonly theme = inject(ThemeService);
  private readonly language = inject(LanguageService);
  private readonly account = signal<MyPreferences | null>(null);

  /** The account's settings; null while signed out or not read yet. */
  readonly current = this.account.asReadonly();

  constructor() {
    const auth = inject(AuthService);
    // The API answers only after the initial password is changed (D17).
    const ready = computed(() => {
      const user = auth.user();
      return user && !user.mustChangePassword ? user.id : null;
    });
    effect(() => {
      const userId = ready();
      untracked(() => {
        this.account.set(null);
        if (userId) {
          // A failure leaves the device's choices; nothing to tell the user.
          this.load().subscribe({ error: () => undefined });
        }
      });
    });
  }

  /** Reads the account's settings and shows the interface with them. */
  load(): Observable<MyPreferences> {
    return this.api.get<MyPreferences>(preferencesApi).pipe(tap((preferences) => this.adopt(preferences)));
  }

  /** Saves what changed; the first save stores every current choice (D83). Reloads when the language changed. */
  save(change: Partial<PreferenceChoices>): Observable<MyPreferences> {
    const first = this.account()?.isSaved === false;
    const body = first ? { ...this.deviceChoices(), ...change } : change;
    return this.api.put<MyPreferences>(preferencesApi, body).pipe(tap((preferences) => this.adopt(preferences)));
  }

  /** The choices in effect: what the screen shows now, and the account's paper and language. */
  choices(): PreferenceChoices {
    const device = this.deviceChoices();
    const account = this.account();
    return account?.isSaved ? { ...device, language: account.language, defaultPaper: account.defaultPaper } : device;
  }

  /** Shows a theme and number style without saving (the profile screen's preview). */
  preview(choices: Pick<PreferenceChoices, 'theme' | 'digits'>): void {
    this.theme.set(toTheme[choices.theme]);
    this.language.setDigits(toDigits[choices.digits]);
  }

  /** The Topbar's theme button: at once on the screen, and on the account (D82). */
  setTheme(theme: ThemePreference): Observable<MyPreferences> {
    this.theme.set(theme);
    return this.save({ theme: fromTheme[theme] });
  }

  /** The Topbar's language button: saved on the account first, or the reload would bring the old one back (D82). */
  setLanguage(language: Language): Observable<MyPreferences> {
    return this.save({ language }).pipe(tap(() => this.language.switchTo(language)));
  }

  private deviceChoices(): PreferenceChoices {
    return {
      language: this.language.language,
      theme: fromTheme[this.theme.preference()],
      digits: fromDigits[this.language.digitsPreference()],
      defaultPaper: 'A4',
    };
  }

  private adopt(preferences: MyPreferences): void {
    this.account.set(preferences);
    if (!preferences.isSaved) {
      return;
    }
    this.preview(preferences);
    this.language.adopt(preferences.language);
  }
}
