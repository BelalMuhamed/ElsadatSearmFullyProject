import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { SessionUser } from '../../core/auth/auth.models';
import { AuthService } from '../../core/auth/auth.service';
import { MyPreferences } from '../../core/preferences/preferences.models';
import { ThemeService } from '../../core/theme/theme.service';
import { ConfirmService } from '../../shared/ui/dialog/confirm';
import { MyProfile, NotificationPreference, NotificationType } from './me.models';
import { ProfilePage } from './profile-page';

const profile: MyProfile = {
  id: 'u-1',
  fullName: 'هشام عادل',
  userName: 'hesham.adel',
  phoneNumber: '01001234567',
  email: 'hesham@example.com',
  userType: 'Employee',
  categoryName: 'محاسب',
  isSuperAdmin: false,
  department: 'الإدارة',
  lastLoginAt: '2026-01-05T06:31:00Z',
};

const preferences: MyPreferences = { isSaved: true, language: 'ar', theme: 'Dark', digits: 'Arabic', defaultPaper: 'A4' };

const notifications: NotificationPreference[] = [
  { type: NotificationType.approvalRequested, enabled: true, canMute: false },
  { type: NotificationType.stockLow, enabled: true, canMute: true },
  { type: NotificationType.offer, enabled: false, canMute: true },
];

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });

describe('ProfilePage (screen 7)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const auth = { user: signal<SessionUser | null>(null), sessionExpired: vi.fn(), changePassword: vi.fn() };
  const confirm = { ask: vi.fn() };

  beforeEach(() => {
    localStorage.clear();
    auth.sessionExpired.mockReset();
    confirm.ask.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideRouter(
          [
            { path: 'me/profile', component: ProfilePage },
            { path: 'elsewhere', children: [] },
          ],
          withComponentInputBinding(),
        ),
        provideHttpClient(withInterceptors([apiInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: auth },
        { provide: ConfirmService, useValue: confirm },
      ],
    });
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    backend.verify();
    localStorage.clear();
  });

  const root = () => harness.routeNativeElement!.parentElement!;
  const find = <T extends HTMLElement>(selector: string) => root().querySelector<T>(selector)!;
  const errors = () => [...root().querySelectorAll('.errt')].map((e) => e.textContent?.trim());

  async function settle(): Promise<void> {
    await new Promise((done) => setTimeout(done));
    await harness.fixture.whenStable();
    harness.detectChanges();
  }

  function type(selector: string, value: string): void {
    const input = find<HTMLInputElement>(selector);
    input.value = value;
    input.dispatchEvent(new Event('input'));
  }

  async function submit(): Promise<void> {
    find('button.submit').click();
    await settle();
  }

  async function open(tab = '', answer: MyProfile = profile): Promise<void> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/me/profile' + (tab && `?tab=${tab}`));
    backend.expectOne('/api/me').flush(ok(answer));
    await settle();
  }

  async function openPreferences(answer: MyPreferences = preferences): Promise<void> {
    await open('preferences');
    backend.expectOne('/api/me/preferences').flush(ok(answer));
    backend.expectOne('/api/notifications/preferences').flush(ok(notifications));
    await settle();
  }

  it('shows who I am and the details tab first', async () => {
    await open();
    expect(find('h1').textContent).toContain('هشام عادل');
    expect(find('.head').textContent).toContain('الإدارة');
    expect(find('.head').textContent).toContain('آخر دخول ٥ يناير ٢٠٢٦');
    expect(find('sr-chip').textContent).toContain('محاسب');
    expect(find('sr-profile-details')).not.toBeNull();
  });

  it('without a department shows the kind of user; the super admin has «كل الصلاحيات»', async () => {
    await open('', { ...profile, department: null, isSuperAdmin: true });
    expect(find('.head').textContent).toContain('موظف');
    expect(find('sr-chip').textContent).toContain('كل الصلاحيات');
  });

  it('keeps the tab in the URL', async () => {
    await open('password');
    expect(find('sr-password-form')).not.toBeNull();
    root().querySelectorAll<HTMLButtonElement>('[role=tab]')[0].click();
    await settle();
    expect(TestBed.inject(Router).url).toBe('/me/profile?tab=details');
    expect(find('sr-profile-details')).not.toBeNull();
  });

  it('offers to try again when the profile cannot be read', async () => {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/me/profile');
    backend.expectOne('/api/me').error(new ProgressEvent('error'), { status: 0 });
    await settle();
    expect(root().textContent).toContain('مقدرناش نجيب بياناتك');
    find('sr-state button').click();
    backend.expectOne('/api/me').flush(ok(profile));
    await settle();
    expect(find('h1').textContent).toContain('هشام عادل');
  });

  describe('البيانات', () => {
    it('saves the email without asking for the password', async () => {
      await open();
      type('.email', 'new@example.com');
      await submit();
      expect(confirm.ask).not.toHaveBeenCalled();
      const put = backend.expectOne('/api/me');
      expect(put.request.body).toEqual({ userName: 'hesham.adel', phoneNumber: '01001234567', email: 'new@example.com' });
      put.flush(ok({ signedOut: false }));
      await settle();
      expect(auth.sessionExpired).not.toHaveBeenCalled();
      expect(find<HTMLInputElement>('.email').value).toBe('new@example.com');
    });

    it('a new letter case of the username is not a new login', async () => {
      await open();
      type('.user-name', 'Hesham.Adel');
      await settle();
      expect(find('.sign-out')).toBeNull();
    });

    it('a new phone needs the password, warns, and signs out (D85)', async () => {
      await open();
      type('.phone', '01111111111');
      await submit();
      expect(errors()).toEqual(['اكتب كلمة المرور الحالية.']);
      expect(find('.sign-out')).not.toBeNull();

      confirm.ask.mockResolvedValueOnce(false);
      type('sr-password input', 'secret');
      await submit();
      backend.expectNone('/api/me');

      confirm.ask.mockResolvedValueOnce(true);
      await submit();
      const put = backend.expectOne('/api/me');
      expect(put.request.body).toMatchObject({ phoneNumber: '01111111111', currentPassword: 'secret' });
      put.flush(ok({ signedOut: true }));
      await settle();
      expect(auth.sessionExpired).toHaveBeenCalledOnce();
    });

    it.each([
      ['User.PhoneTaken', 'الرقم ده متسجل'],
      ['Auth.WrongPassword', 'الكلمة غلط'],
    ])('puts %s under its field', async (code, message) => {
      await open();
      confirm.ask.mockResolvedValue(true);
      type('.phone', '01111111111');
      await settle();
      type('sr-password input', 'secret');
      await submit();
      backend.expectOne('/api/me').flush({ isSuccess: false, statusCode: 409, code, message }, { status: 409, statusText: 'x' });
      await settle();
      expect(errors()).toEqual([message]);
      expect(find('.alert')).toBeNull();
    });

    it('checks the values before sending', async () => {
      await open();
      type('.user-name', 'هشام عادل');
      type('.phone', '12');
      type('.email', 'x');
      await submit();
      expect(errors().length).toBe(4);
      backend.expectNone('/api/me');
    });
  });

  describe('التفضيلات', () => {
    const pick = (group: string, index: number) => root().querySelectorAll<HTMLButtonElement>(`sr-seg.${group} button`)[index].click();
    const switches = () => [...root().querySelectorAll<HTMLButtonElement>('[role=switch]')];

    it('saves only the notifications that changed, then the settings', async () => {
      await openPreferences();
      const named = (label: string) => switches().find((s) => s.getAttribute('aria-label') === label)!;
      expect(named('العروض').getAttribute('aria-checked')).toBe('false');
      expect(named('طلبات الموافقة').getAttribute('aria-disabled')).toBe('true');

      named('العروض').click();
      named('نقص المخزون').click();
      named('نقص المخزون').click(); // back as it was
      pick('paper', 1);
      find('button.save').click();
      const first = backend.expectOne('/api/notifications/preferences');
      expect(first.request.body).toEqual({ items: [{ type: NotificationType.offer, enabled: true }] });
      first.flush(ok(notifications.map((n) => ({ ...n, enabled: true }))));
      const second = backend.expectOne('/api/me/preferences');
      expect(second.request.body).toEqual({ language: 'ar', theme: 'Dark', digits: 'Arabic', defaultPaper: 'A5' });
      second.flush(ok({ ...preferences, defaultPaper: 'A5' }));
      await settle();
      expect(named('العروض').getAttribute('aria-checked')).toBe('true');
    });

    it('shows the theme at once, and puts it back when leaving without saving', async () => {
      await openPreferences();
      const theme = TestBed.inject(ThemeService);
      pick('theme', 1);
      expect(theme.preference()).toBe('light');
      await harness.navigateByUrl('/elsewhere');
      expect(theme.preference()).toBe('dark');
    });

    it('keeps the theme once saved', async () => {
      await openPreferences();
      pick('theme', 1);
      find('button.save').click();
      backend.expectOne('/api/me/preferences').flush(ok({ ...preferences, theme: 'Light' }));
      await settle();
      await harness.navigateByUrl('/elsewhere');
      expect(TestBed.inject(ThemeService).preference()).toBe('light');
    });

    it('offers to try again when they cannot be read, and says why a save failed', async () => {
      await open('preferences');
      backend.expectOne('/api/me/preferences').error(new ProgressEvent('error'), { status: 0 });
      expect(backend.match('/api/notifications/preferences').every((r) => r.cancelled)).toBe(true);
      await settle();
      expect(root().textContent).toContain('مقدرناش نجيب تفضيلاتك');
      find('sr-state button').click();
      backend.expectOne('/api/me/preferences').flush(ok(preferences));
      backend.expectOne('/api/notifications/preferences').flush(ok(notifications));
      await settle();
      find('button.save').click();
      backend.expectOne('/api/me/preferences').error(new ProgressEvent('error'), { status: 0 });
      await settle();
      expect(find('.alert').textContent).toContain('مفيش اتصال');
    });
  });
});
