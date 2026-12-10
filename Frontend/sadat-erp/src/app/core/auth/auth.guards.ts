import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { catchError, map, of } from 'rxjs';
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
 * A page that needs `permission` (D51: no code = everyone signed in). Before refusing, the
 * permissions are read again, so one granted a minute ago opens the page (D90). Still without it →
 * the forbidden page, told which page (route data `label`), which permission and what was asked for;
 * the API refuses the data anyway.
 */
export function permissionGuard(permission: string | null | undefined): CanActivateFn {
  return (route, state) => {
    const auth = inject(AuthService);
    if (auth.can(permission)) {
      return true;
    }
    const router = inject(Router);
    const label: unknown = route.data['label'];
    const refuse = () =>
      router.createUrlTree([authPaths.forbidden], {
        queryParams: { page: typeof label === 'string' && label ? label : null, permission, url: state.url },
      });
    return auth.reloadAccess().pipe(
      map(() => auth.can(permission) || refuse()),
      catchError(() => of(refuse())),
    );
  };
}

/** The login screen is for signed-out users; a signed-in user goes home. */
export const guestGuard: CanActivateFn = () => !inject(AuthService).isSignedIn() || inject(Router).createUrlTree(['/']);
