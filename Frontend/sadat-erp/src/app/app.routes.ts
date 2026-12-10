import { isDevMode } from '@angular/core';
import { Route, Routes } from '@angular/router';
import { authGuard, guestGuard, permissionGuard } from './core/auth/auth.guards';
import { navGroups } from './layout/nav/nav-items';

/** Development-only pages (FE-S1 tokens, FE-S3 components, FE-S4 lists): not present in production builds. */
const devRoutes: Routes = [
  { path: 'dev/tokens', loadComponent: () => import('./features/dev/tokens-page').then((m) => m.TokensPage) },
  { path: 'dev/components', loadComponent: () => import('./features/dev/components-page').then((m) => m.ComponentsPage) },
  { path: 'dev/lists', loadComponent: () => import('./features/dev/lists-page').then((m) => m.ListsPage) },
];

const statusPage = () => import('./features/status/status-page').then((m) => m.StatusPage);
const comingSoon = () => import('./features/placeholder/coming-soon-page').then((m) => m.ComingSoonPage);

/** A page whose module isn't built yet: the «لسه بتتبني» page under its own name and permission. */
function placeholder(path: string, label: string, permission?: string): Route {
  return {
    path,
    title: label,
    canActivate: [permissionGuard(permission)],
    loadComponent: comingSoon,
    data: { label },
  };
}

/** One route per Sidebar item (FE-S2); each module swaps its placeholder for the real screen. */
const navRoutes: Routes = navGroups.flatMap((group) =>
  group.items.length === 0
    ? [{ ...placeholder(group.path, group.label), pathMatch: 'full' as const }]
    : group.items.map((item) => placeholder(`${group.path}/${item.path}`, item.label, item.permission)),
);

export const routes: Routes = [
  {
    path: 'login',
    title: $localize`:@@route.login:تسجيل الدخول`,
    canActivate: [guestGuard],
    loadComponent: () => import('./features/auth/login-page').then((m) => m.LoginPage),
  },
  {
    path: 'forgot-password',
    title: $localize`:@@route.forgotPassword:نسيت كلمة المرور`,
    canActivate: [guestGuard],
    loadComponent: () => import('./features/auth/forgot-password-page').then((m) => m.ForgotPasswordPage),
  },
  {
    path: 'change-password',
    title: $localize`:@@route.changePassword:تغيير كلمة المرور`,
    canActivate: [authGuard],
    loadComponent: () => import('./features/auth/change-password-page').then((m) => m.ChangePasswordPage),
  },
  ...(isDevMode() ? devRoutes : []),
  {
    path: '',
    canActivate: [authGuard],
    canActivateChild: [authGuard],
    loadComponent: () => import('./layout/shell/shell').then((m) => m.Shell),
    children: [
      ...navRoutes,
      placeholder('approvals', $localize`:@@route.approvals:مركز الموافقات`),
      placeholder('notifications', $localize`:@@route.notifications:الإشعارات`),
      {
        path: 'forbidden',
        title: $localize`:@@route.forbidden:مش معاك صلاحية`,
        loadComponent: statusPage,
        data: { kind: 'forbidden' },
      },
      { path: '**', title: $localize`:@@route.notFound:الصفحة مش موجودة`, loadComponent: statusPage, data: { kind: 'notFound' } },
    ],
  },
];
