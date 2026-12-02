import { isDevMode } from '@angular/core';
import { Routes } from '@angular/router';
import { authGuard, guestGuard } from './core/auth/auth.guards';

/** Development-only pages (FE-S1): not present in production builds. */
const devRoutes: Routes = [
  { path: 'dev/tokens', loadComponent: () => import('./features/dev/tokens-page').then((m) => m.TokensPage) },
];

export const routes: Routes = [
  {
    path: 'login',
    title: $localize`:@@route.login:تسجيل الدخول`,
    canActivate: [guestGuard],
    loadComponent: () => import('./features/auth/login-page').then((m) => m.LoginPage),
  },
  {
    path: 'change-password',
    title: $localize`:@@route.changePassword:تغيير كلمة المرور`,
    canActivate: [authGuard],
    loadComponent: () => import('./features/auth/change-password-page').then((m) => m.ChangePasswordPage),
  },
  ...(isDevMode() ? devRoutes : []),
  // FE-S2 part 4 replaces this with the shell and its 49 Sidebar routes.
  {
    path: '',
    pathMatch: 'full',
    title: $localize`:@@route.home:الرئيسية`,
    canActivate: [authGuard],
    loadComponent: () => import('./features/placeholder/coming-soon-page').then((m) => m.ComingSoonPage),
  },
];
