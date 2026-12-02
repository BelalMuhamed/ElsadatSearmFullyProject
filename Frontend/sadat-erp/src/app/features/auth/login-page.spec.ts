import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { authInterceptor } from '../../core/auth/auth.interceptor';
import { LoginPage } from './login-page';

describe('LoginPage (screen 1)', () => {
  let backend: HttpTestingController;
  let router: Router;

  function create(returnUrl: string | null = null) {
    TestBed.configureTestingModule({
      imports: [LoginPage],
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([apiInterceptor, authInterceptor])),
        provideHttpClientTesting(),
        { provide: ActivatedRoute, useValue: { snapshot: { queryParamMap: convertToParamMap(returnUrl ? { returnUrl } : {}) } } },
      ],
    });
    backend = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
    const fixture = TestBed.createComponent(LoginPage);
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    const type = (selector: string, value: string) => {
      const input = element.querySelector<HTMLInputElement>(selector)!;
      input.value = value;
      input.dispatchEvent(new Event('input'));
    };
    const submit = async () => {
      element.querySelector<HTMLButtonElement>('button.submit')!.click();
      await fixture.whenStable();
      fixture.detectChanges();
    };
    return { element, type, submit, fixture };
  }

  afterEach(() => {
    backend.verify();
    localStorage.clear();
    sessionStorage.clear();
  });

  it('flags empty fields and sends nothing', async () => {
    const { element, submit } = create();
    await submit();
    expect(element.querySelectorAll('.field-error').length).toBe(2);
    backend.expectNone('/api/auth/login');
  });

  it('shows the server message and trace id, and clears the password', async () => {
    const { element, type, submit, fixture } = create();
    type('#identifier', 'nobody');
    type('#password', 'wrong');
    await submit();
    backend
      .expectOne('/api/auth/login')
      .flush({ isSuccess: false, statusCode: 401, code: 'Auth.InvalidCredentials', message: 'بيانات الدخول غير صحيحة', traceId: '00-t' }, { status: 401, statusText: 'x' });
    await fixture.whenStable();
    fixture.detectChanges();
    expect(element.querySelector('.alert')?.textContent).toContain('بيانات الدخول غير صحيحة');
    expect(element.querySelector('.trace')?.textContent).toContain('00-t');
    expect(element.querySelector<HTMLInputElement>('#password')!.value).toBe('');
    expect(element.querySelectorAll('.field-error').length).toBe(0);
  });

  it('returns to the asked page after sign-in', async () => {
    const { type, submit } = create('/sales/invoices');
    type('#identifier', 'mohamed');
    type('#password', 'secret');
    await submit();
    backend.expectOne('/api/auth/login').flush({ isSuccess: true, statusCode: 200, data: authData(false) });
    expect(router.navigateByUrl).toHaveBeenCalledWith('/sales/invoices');
  });

  it('sends a user with a temporary password to change it first (D17)', async () => {
    const { type, submit } = create('/sales/invoices');
    type('#identifier', 'mohamed');
    type('#password', 'secret');
    await submit();
    backend.expectOne('/api/auth/login').flush({ isSuccess: true, statusCode: 200, data: authData(true) });
    expect(router.navigateByUrl).toHaveBeenCalledWith('/change-password');
  });
});

function authData(mustChangePassword: boolean): object {
  return {
    userName: 'محمد',
    userMail: 'm@example.com',
    accessToken: 'a',
    refreshToken: 'r',
    role: 'Accountant',
    permissions: [],
    accessTokenExpiresAt: '2026-12-02T10:00:00Z',
    mustChangePassword,
  };
}
