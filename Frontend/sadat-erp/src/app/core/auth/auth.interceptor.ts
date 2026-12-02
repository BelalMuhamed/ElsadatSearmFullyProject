import { HttpErrorResponse, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, switchMap, throwError } from 'rxjs';
import { ApiClient, API_BASE_URL } from '../api/api-client';
import { isApiUrl } from '../api/api.interceptor';
import { AuthService } from './auth.service';

/** Calls made without a session: they never carry a token and never trigger a refresh. */
const anonymousPaths = ['auth/login', 'auth/refresh'];

/**
 * Adds the access token to API calls; on 401 refreshes once (shared by every call that failed at
 * the same time) and repeats the call. When the server refuses the refresh, the session ends and
 * the user goes back to the login screen with the page they were on.
 *
 * Registered after `apiInterceptor`, so it sees the raw `HttpErrorResponse`.
 */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const api = inject(ApiClient);
  if (!isApiUrl(request.url, inject(API_BASE_URL)) || anonymousPaths.some((path) => request.url === api.url(path))) {
    return next(request);
  }
  const auth = inject(AuthService);
  return next(withToken(request, auth.accessToken)).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse) || error.status !== 401) {
        return throwError(() => error);
      }
      if (!auth.canRefresh) {
        auth.sessionExpired();
        return throwError(() => error);
      }
      return auth.refresh().pipe(
        catchError(() => {
          // A refused refresh already cleared the tokens; offline keeps them so the user can retry.
          if (!auth.canRefresh) {
            auth.sessionExpired();
          }
          return throwError(() => error);
        }),
        switchMap((token) => next(withToken(request, token))),
      );
    }),
  );
};

function withToken<T>(request: HttpRequest<T>, token: string | null): HttpRequest<T> {
  return token ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : request;
}
