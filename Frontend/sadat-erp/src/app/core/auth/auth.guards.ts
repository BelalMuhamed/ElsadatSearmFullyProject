import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService, authPaths, safeReturnUrl } from './auth.service';

/**
 * The app's pages need a signed-in user. Signed out → the login screen, then back here. A user who
 * must change the initial password (D17) only reaches the change-password page.
 */
export const authGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  const user = auth.user();
  if (!user) {
    return router.createUrlTree([authPaths.login], { queryParams: { returnUrl: safeReturnUrl(state.url) } });
  }
  if (user.mustChangePassword && !state.url.startsWith(authPaths.changePassword)) {
    return router.createUrlTree([authPaths.changePassword]);
  }
  return true;
};

/**
 * A page that needs `permission` (D51: no code = everyone signed in). Without it → the forbidden
 * page, naming the page (route data `label`); the API refuses the data anyway.
 */
export function permissionGuard(permission: string | null | undefined): CanActivateFn {
  return (route) => {
    if (inject(AuthService).can(permission)) {
      return true;
    }
    const page: unknown = route.data['label'];
    return inject(Router).createUrlTree([authPaths.forbidden], {
      queryParams: typeof page === 'string' && page ? { page } : {},
    });
  };
}

/** The login screen is for signed-out users; a signed-in user goes home. */
export const guestGuard: CanActivateFn = () => !inject(AuthService).isSignedIn() || inject(Router).createUrlTree(['/']);
