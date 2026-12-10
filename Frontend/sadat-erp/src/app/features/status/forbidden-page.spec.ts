import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { of, tap } from 'rxjs';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { ForbiddenPage } from './forbidden-page';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });
const refused = { page: 'فواتير الشراء', permission: 'Purchases.Invoices.View', url: '/purchases/invoices?x=1' };

describe('ForbiddenPage (screen 14)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  let router: Router;
  let allowed = false;
  let allowedAfterReload = false;
  const auth = {
    user: () => ({ id: 'u-1' }),
    can: () => allowed,
    reloadAccess: () => of(undefined).pipe(tap(() => (allowed = allowedAfterReload))),
  };

  beforeEach(() => {
    allowed = allowedAfterReload = false;
    TestBed.configureTestingModule({
      providers: [
        provideRouter(
          [
            { path: 'forbidden', component: ForbiddenPage },
            { path: 'purchases/invoices', children: [] },
          ],
          withComponentInputBinding(),
        ),
        provideHttpClient(withInterceptors([apiInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: auth },
      ],
    });
    backend = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
  });

  afterEach(() => backend.verify());

  const root = () => harness.routeNativeElement!.parentElement!;
  const text = () => root().textContent!.replace(/\s+/g, ' ');
  const errors = () => [...root().querySelectorAll('.errt')].map((e) => e.textContent?.trim());

  async function settle(): Promise<void> {
    for (let turn = 0; turn < 2; turn++) {
      await new Promise((done) => setTimeout(done));
      harness.detectChanges();
    }
  }

  async function open(queryParams: Record<string, string> = refused, categoryName: string | null = 'محاسب مبيعات'): Promise<void> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(router.serializeUrl(router.createUrlTree(['/forbidden'], { queryParams })));
    backend.expectOne('/api/me').flush(ok({ categoryName }));
    await settle();
  }

  async function ask(reason: string): Promise<void> {
    const box = root().querySelector('textarea')!;
    box.value = reason;
    box.dispatchEvent(new Event('input'));
    root().querySelector<HTMLButtonElement>('.ask')!.click();
    await settle();
  }

  it('says which permission, and what my category is', async () => {
    await open();
    expect(text()).toContain('الصفحة دي محتاجة صلاحية «فواتير الشراء · عرض»');
    expect(text()).toContain('إنت على فئة «محاسب مبيعات»');
    expect(root().querySelector('textarea')!.classList).not.toContain('err'); // empty, but not touched yet
  });

  it('sends the request with its reason', async () => {
    await open();
    await ask('   ');
    expect(errors()).toEqual(['اكتب محتاجها في إيه، علشان اللي هيوافق يعرف.']);
    expect(root().querySelector('textarea')!.classList).toContain('err');
    await ask(' محتاج أراجع الأسعار ');
    const call = backend.expectOne('/api/permission-requests');
    expect(call.request.body).toEqual({ permissionCode: 'Purchases.Invoices.View', reason: 'محتاج أراجع الأسعار' });
    call.flush(ok({ approvalRequestId: 88 }));
    await settle();
    expect(root().querySelector('.sent')!.textContent).toContain('طلبك اتبعت');
    expect(root().querySelector('form')).toBeNull();
  });

  it('says when it was asked for before, and shows any other failure', async () => {
    await open();
    const fail = async (status: number, code: string) => {
      await ask('محتاجها');
      backend
        .expectOne('/api/permission-requests')
        .flush({ isSuccess: false, statusCode: status, code, message: 'من السيرفر' }, { status, statusText: 'x' });
      await settle();
    };
    await fail(400, 'Permission.Unknown');
    expect(root().querySelector('.alert')!.textContent).toContain('من السيرفر');
    await fail(409, 'Approval.AlreadyPending');
    expect(root().querySelector('.sent')!.textContent).toContain('لسه مستني رد');
  });

  it('«جرّب تاني» opens the page once the permission came', async () => {
    await open();
    const again = () => root().querySelector<HTMLButtonElement>('.again')!;
    again().click();
    await settle();
    expect(text()).toContain('لسه الصلاحية مش معاك');
    allowedAfterReload = true;
    again().click();
    await settle();
    expect(router.url).toBe('/purchases/invoices?x=1');
  });

  it('a request for what I already hold opens the page', async () => {
    await open();
    allowedAfterReload = true;
    await ask('محتاجها');
    backend
      .expectOne('/api/permission-requests')
      .flush({ isSuccess: false, statusCode: 409, code: 'Permission.AlreadyHeld', message: 'x' }, { status: 409, statusText: 'x' });
    await settle();
    expect(router.url).toBe('/purchases/invoices?x=1');
  });

  it('without a named permission there is nothing to ask for', async () => {
    await open({}, null);
    expect(root().querySelector('form')).toBeNull();
    expect(root().querySelector('.again')).toBeNull();
    expect(text()).toContain('رجوع للرئيسية');
  });
});
