import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { AuthService } from '../core/auth/auth.service';
import { SessionUser } from '../core/auth/auth.models';
import { navGroups } from './nav/nav-items';
import { Sidebar } from './sidebar/sidebar';
import { TopCounts } from './topbar/top-counts.service';
import { Topbar } from './topbar/topbar';

@Component({ template: '' })
class Blank {}

function userWith(permissions: string[], isSuperAdmin = false): SessionUser {
  return {
    id: 'u-1',
    name: 'محمد علي',
    userName: 'mohamed.ali',
    isSuperAdmin,
    permissions: new Set(permissions),
    mustChangePassword: false,
  };
}

function fakeAuth(user: SessionUser) {
  return {
    user: signal(user),
    can: (code?: string) => !code || user.isSuperAdmin || user.permissions.has(code),
    logout: vi.fn(),
  };
}

const allPaths = navGroups.flatMap((g) => (g.items.length ? g.items.map((i) => `${g.path}/${i.path}`) : [g.path]));

describe('Sidebar', () => {
  async function render(user: SessionUser, url = '/', groups: Record<string, number> = {}) {
    TestBed.configureTestingModule({
      imports: [Sidebar],
      providers: [
        provideRouter(allPaths.map((path) => ({ path, component: Blank }))),
        { provide: AuthService, useValue: fakeAuth(user) },
        { provide: TopCounts, useValue: { groups: signal(groups) } },
      ],
    });
    await TestBed.inject(Router).navigateByUrl(url);
    const fixture = TestBed.createComponent(Sidebar);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  it('has 11 groups and an item per screen of the mockup, plus «الأقسام» (D100)', () => {
    expect(navGroups.length).toBe(11);
    expect(navGroups.reduce((n, g) => n + g.items.length, 0)).toBe(54);
    expect(new Set(allPaths).size).toBe(allPaths.length);
  });

  it('hides items whose permission the user lacks; items without a code show for everyone (D51)', async () => {
    const element = await render(userWith([]), '/hr/attendance');
    const hrItems = [...element.querySelectorAll('#nav-hr a')].map((a) => a.getAttribute('href'));
    expect(hrItems).not.toContain('/hr/employees');
    expect(hrItems).toContain('/hr/attendance');
    // All but «المشتريات» and «المخازن»: every item of them has its permission.
    expect(element.querySelectorAll('.groups > li').length).toBe(9);
  });

  it('shows everything to the super admin', async () => {
    const element = await render(userWith([], true), '/hr/attendance');
    expect([...element.querySelectorAll('#nav-hr a')].map((a) => a.getAttribute('href'))).toContain('/hr/employees');
  });

  it('opens the current group and marks the current item (longest match)', async () => {
    const element = await render(userWith([]), '/sales/invoices/new');
    expect(element.querySelector('button[aria-controls="nav-sales"]')?.getAttribute('aria-expanded')).toBe('true');
    expect(element.querySelector('button[aria-controls="nav-hr"]')?.getAttribute('aria-expanded')).toBe('false');
    const current = [...element.querySelectorAll('[aria-current="page"]')].map((a) => a.getAttribute('href'));
    expect(current).toEqual(['/sales/invoices/new']);
  });

  it('shows the number of a group that has one, but not of the open group (mockup)', async () => {
    const element = await render(userWith([]), '/reps/list', { sales: 3, reps: 4 });
    const badge = (group: string) => element.querySelector(`button[aria-controls="nav-${group}"] .badge`)?.textContent?.trim();
    expect(badge('sales')).toBe('٣');
    expect(badge('reps')).toBeUndefined();
    expect(badge('hr')).toBeUndefined();
  });
});

describe('Topbar counts', () => {
  it('reads both numbers and shows them only when above zero', async () => {
    TestBed.configureTestingModule({
      imports: [Topbar],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), TopCounts],
    });
    const backend = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(Topbar);
    fixture.detectChanges();
    backend.expectOne('/api/me/badges').flush({ isSuccess: true, data: { approvals: 12, notifications: 0, groups: {} } });
    fixture.detectChanges();
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('.approvals .count')?.textContent?.trim()).toBe('١٢');
    expect(element.querySelector('.dot')).toBeNull();
    expect(element.querySelector('input[type=search]')?.hasAttribute('disabled')).toBe(true);
    backend.verify();
  });
});
