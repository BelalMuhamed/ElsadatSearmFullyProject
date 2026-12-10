import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { authInterceptor } from '../../core/auth/auth.interceptor';
import { ForgotPasswordPage } from './forgot-password-page';

describe('ForgotPasswordPage (screen 2)', () => {
  let backend: HttpTestingController;

  function create() {
    TestBed.configureTestingModule({
      imports: [ForgotPasswordPage],
      providers: [provideRouter([]), provideHttpClient(withInterceptors([apiInterceptor, authInterceptor])), provideHttpClientTesting()],
    });
    backend = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(ForgotPasswordPage);
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    const settle = async () => {
      await fixture.whenStable();
      fixture.detectChanges();
    };
    const ask = async (identifier: string) => {
      const input = element.querySelector<HTMLInputElement>('#identifier')!;
      input.value = identifier;
      input.dispatchEvent(new Event('input'));
      element.querySelector<HTMLButtonElement>('button.submit')!.click();
      await settle();
    };
    return { element, ask, settle };
  }

  afterEach(() => backend.verify());

  it('flags an empty box and sends nothing', async () => {
    const { element, ask } = create();
    await ask('   ');
    expect(element.querySelector('.errt')?.textContent).toContain('اكتب اسم المستخدم أو الموبايل');
    backend.expectNone('/api/auth/forgot-password');
  });

  it('says «اتبعت» whatever the account', async () => {
    const { element, ask, settle } = create();
    await ask(' 01001234567 ');
    const request = backend.expectOne('/api/auth/forgot-password');
    expect(request.request.body).toEqual({ identifier: '01001234567' });
    expect(element.querySelector('.sent')).toBeNull();
    request.flush({ isSuccess: true, statusCode: 200, data: null });
    await settle();
    expect(element.querySelector('[role=status] .sent')?.textContent).toContain('اتبعت.');
  });

  it('shows the server message when there were too many requests', async () => {
    const { element, ask, settle } = create();
    await ask('mohamed');
    backend
      .expectOne('/api/auth/forgot-password')
      .flush({ isSuccess: false, statusCode: 429, code: 'Common.TooManyRequests', message: 'محاولات كتير' }, { status: 429, statusText: 'x' });
    await settle();
    expect(element.querySelector('.alert')?.textContent).toContain('محاولات كتير');
    expect(element.querySelector('.sent')).toBeNull();
  });
});
