import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { PasswordForm } from './password-form';

describe('PasswordForm (M1-S5)', () => {
  let backend: HttpTestingController;

  function create() {
    TestBed.configureTestingModule({
      imports: [PasswordForm],
      providers: [provideRouter([]), provideHttpClient(withInterceptors([apiInterceptor])), provideHttpClientTesting()],
    });
    backend = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(PasswordForm);
    const changed = vi.fn();
    fixture.componentInstance.changed.subscribe(changed);
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    const settle = async () => {
      // The submit action's promises finish over several microtasks: wait for a whole turn.
      await new Promise((done) => setTimeout(done));
      await fixture.whenStable();
      fixture.detectChanges();
    };
    const submit = async (current: string, next: string, confirm: string) => {
      for (const [name, value] of Object.entries({ current, new: next, confirm })) {
        const input = element.querySelector<HTMLInputElement>(`sr-password.${name} input`)!;
        input.value = value;
        input.dispatchEvent(new Event('input'));
      }
      element.querySelector<HTMLButtonElement>('button.submit')!.click();
      await settle();
    };
    const errors = () => [...element.querySelectorAll('.errt')].map((e) => e.textContent?.trim());
    return { element, submit, settle, errors, changed };
  }

  afterEach(() => backend.verify());

  it('needs the current password and the new one twice', async () => {
    const { submit, errors } = create();
    await submit('', '', '');
    expect(errors()).toEqual(['اكتب كلمة المرور الحالية.', 'اكتب كلمة المرور الجديدة.']);
    await submit('old', 'new-1', 'new-2');
    expect(errors()).toEqual(['مش زي كلمة المرور الجديدة.']);
    backend.expectNone('/api/me/password');
  });

  it('changes it, empties the boxes and says so', async () => {
    const { element, submit, settle, errors, changed } = create();
    await submit('old', 'new-1', 'new-1');
    backend.expectOne('/api/me/password').flush({ isSuccess: true, statusCode: 200, data: { accessToken: 'a2' } });
    await settle();
    expect(changed).toHaveBeenCalledOnce();
    expect(element.querySelector<HTMLInputElement>('sr-password.new input')!.value).toBe('');
    expect(errors()).toEqual([]);
  });

  it('puts a wrong current password under its box, until it is edited', async () => {
    const { element, submit, settle, errors, changed } = create();
    await submit('bad', 'new-1', 'new-1');
    backend
      .expectOne('/api/me/password')
      .flush({ isSuccess: false, statusCode: 400, code: 'Auth.WrongPassword', message: 'الحالية غلط' }, { status: 400, statusText: 'x' });
    await settle();
    expect(errors()).toEqual(['الحالية غلط']);
    expect(changed).not.toHaveBeenCalled();
    const input = element.querySelector<HTMLInputElement>('sr-password.current input')!;
    input.value = 'old';
    input.dispatchEvent(new Event('input'));
    await settle();
    expect(errors()).toEqual([]);
  });

  it('shows every broken rule under the new password', async () => {
    const { submit, settle, errors } = create();
    await submit('old', 'x', 'x');
    backend.expectOne('/api/me/password').flush(
      { isSuccess: false, statusCode: 400, code: 'Common.ValidationFailed', message: 'راجع', errors: { newPassword: ['قصيرة.', 'محتاجة رقم.'] } },
      { status: 400, statusText: 'x' },
    );
    await settle();
    expect(errors()).toEqual(['قصيرة. محتاجة رقم.']);
  });

  it('shows any other failure above the form', async () => {
    const { element, submit, settle } = create();
    await submit('old', 'new-1', 'new-1');
    backend.expectOne('/api/me/password').error(new ProgressEvent('error'), { status: 0 });
    await settle();
    expect(element.querySelector('.alert')?.textContent).toContain('مفيش اتصال');
  });
});
