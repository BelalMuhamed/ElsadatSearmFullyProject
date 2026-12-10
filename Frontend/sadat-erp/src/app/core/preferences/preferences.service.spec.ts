import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { apiInterceptor } from '../api/api.interceptor';
import { SessionUser } from '../auth/auth.models';
import { AuthService } from '../auth/auth.service';
import { LanguageService } from '../i18n/language.service';
import { ThemeService } from '../theme/theme.service';
import { MyPreferences } from './preferences.models';
import { PreferencesService } from './preferences.service';

const url = '/api/me/preferences';

function user(overrides: Partial<SessionUser> = {}): SessionUser {
  return { id: 'u-1', name: 'محمد', userName: 'm', isSuperAdmin: false, permissions: new Set(), mustChangePassword: false, ...overrides };
}

function saved(overrides: Partial<MyPreferences> = {}): object {
  const data: MyPreferences = { isSaved: true, language: 'ar', theme: 'Dark', digits: 'Arabic', defaultPaper: 'A4', ...overrides };
  return { isSuccess: true, statusCode: 200, data };
}

describe('PreferencesService (M1-S5, D82, D83)', () => {
  const signedIn = signal<SessionUser | null>(null);
  let backend: HttpTestingController;
  let service: PreferencesService;
  let theme: ThemeService;
  let language: LanguageService;

  beforeEach(() => {
    localStorage.clear();
    signedIn.set(null);
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([apiInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: { user: signedIn } },
      ],
    });
    backend = TestBed.inject(HttpTestingController);
    theme = TestBed.inject(ThemeService);
    language = TestBed.inject(LanguageService);
    service = TestBed.inject(PreferencesService);
    TestBed.tick();
  });

  afterEach(() => {
    backend.verify();
    localStorage.clear();
  });

  function signIn(preferences: object): void {
    signedIn.set(user());
    TestBed.tick();
    backend.expectOne(url).flush(preferences);
  }

  it('reads the account settings after sign-in, and they win over the device', () => {
    theme.set('light');
    signIn(saved({ theme: 'System', digits: 'Latin' }));
    expect(theme.preference()).toBe('system');
    expect(language.digitsPreference()).toBe('latn');
    expect(service.choices()).toMatchObject({ theme: 'System', digits: 'Latin', defaultPaper: 'A4' });
  });

  it('asks once per user: not before the password is changed, not after each silent refresh', () => {
    signedIn.set(user({ mustChangePassword: true }));
    TestBed.tick();
    backend.expectNone(url);
    signIn(saved());
    signedIn.set(user());
    TestBed.tick();
    backend.expectNone(url);
  });

  it('keeps the device choices until the first save, which stores all of them (D83)', () => {
    theme.set('light');
    signIn(saved({ isSaved: false }));
    expect(theme.preference()).toBe('light');
    expect(service.choices()).toEqual({ language: 'ar', theme: 'Light', digits: 'Arabic', defaultPaper: 'A4' });

    service.save({ defaultPaper: 'A5' }).subscribe();
    const put = backend.expectOne(url);
    expect(put.request.body).toEqual({ language: 'ar', theme: 'Light', digits: 'Arabic', defaultPaper: 'A5' });
    put.flush(saved({ theme: 'Light', defaultPaper: 'A5' }));

    service.setTheme('dark').subscribe();
    const second = backend.expectOne(url);
    expect(second.request.body).toEqual({ theme: 'Dark' });
    second.flush(saved({ defaultPaper: 'A5' }));
  });

  it('saves the language before the reload; a failure stays in this language (D82)', () => {
    signIn(saved());
    const switchTo = vi.spyOn(language, 'switchTo').mockImplementation(() => undefined);
    service.setLanguage('en').subscribe({ error: () => undefined });
    backend.expectOne(url).error(new ProgressEvent('error'), { status: 0 });
    expect(switchTo).not.toHaveBeenCalled();

    service.setLanguage('en').subscribe();
    const put = backend.expectOne(url);
    expect(put.request.body).toEqual({ language: 'en' });
    put.flush(saved({ language: 'en' }));
    expect(switchTo).toHaveBeenCalledWith('en');
  });

  it('leaves the device as it is when the settings cannot be read', () => {
    theme.set('light');
    signedIn.set(user());
    TestBed.tick();
    backend.expectOne(url).error(new ProgressEvent('error'), { status: 0 });
    expect(theme.preference()).toBe('light');
    expect(service.current()).toBeNull();
  });
});
