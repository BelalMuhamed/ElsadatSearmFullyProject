import { isDevMode } from '@angular/core';
import { Routes } from '@angular/router';

/** Development-only pages (FE-S1): not present in production builds. */
const devRoutes: Routes = [
  { path: 'dev/tokens', loadComponent: () => import('./features/dev/tokens-page').then((m) => m.TokensPage) },
];

export const routes: Routes = [...(isDevMode() ? devRoutes : [])];
