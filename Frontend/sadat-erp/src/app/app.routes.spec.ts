import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { of } from 'rxjs';
import { TestBed } from '@angular/core/testing';
import { Title } from '@angular/platform-browser';
import { Router, TitleStrategy, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from './app.routes';
import { SessionUser } from './core/auth/auth.models';
import { AuthService } from './core/auth/auth.service';
import { SrTitleStrategy } from './core/title/title-strategy';

// These load the real screens on demand, which is slow while the whole suite runs.
describe('app routes (FE-S2)', { timeout: 15_000 }, () => {
  let harness: RouterTestingHarness;
  let router: Router;

  beforeEach(async () => {
    const user: SessionUser = {
      id: 'u-1',
      name: 'محمد',
      userName: 'mohamed',
      isSuperAdmin: false,
      permissions: new Set(),
      mustChangePassword: false,
    };
    TestBed.configureTestingModule({
      providers: [
        provideRouter(routes, withComponentInputBinding()),
        { provide: TitleStrategy, useClass: SrTitleStrategy },
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: AuthService,
          useValue: {
            user: signal(user),
            isSignedIn: signal(true),
            can: (code?: string) => !code,
            reloadAccess: () => of(undefined),
            logout: vi.fn(),
          },
        },
      ],
    });
    harness = await RouterTestingHarness.create();
    router = TestBed.inject(Router);
  });

  const text = () => (harness.routeNativeElement?.ownerDocument.body.textContent ?? '').replace(/\s+/g, ' ');

  it('opens a Sidebar item on its placeholder, with the tab title', async () => {
    await harness.navigateByUrl('/sales/invoices');
    expect(text()).toContain('فواتير البيع');
    expect(text()).toContain('الشاشة دي لسه بتتبني.');
    expect(TestBed.inject(Title).getTitle()).toBe('فواتير البيع — Sadat Searm');
  });

  it('sends a page without its permission to «ممنوع», naming the page', async () => {
    await harness.navigateByUrl('/hr/employees');
    expect(router.parseUrl(router.url).queryParams).toEqual({ page: 'الموظفين', permission: 'HR.Employees.View', url: '/hr/employees' });
    expect(text()).toContain('الصفحة دي محتاجة صلاحية «الموظفين · عرض»');
  });

  it('shows the missing-page state for an unknown address', async () => {
    await harness.navigateByUrl('/no/such/page');
    expect(text()).toContain('الصفحة دي مش موجودة');
    expect(TestBed.inject(Title).getTitle()).toBe('الصفحة مش موجودة — Sadat Searm');
  });
});
