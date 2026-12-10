import { ApplicationConfig, inject, provideAppInitializer, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import { TitleStrategy, provideRouter, withComponentInputBinding } from '@angular/router';
import { routes } from './app.routes';
import { apiInterceptor } from './core/api/api.interceptor';
import { authInterceptor } from './core/auth/auth.interceptor';
import { AuthService } from './core/auth/auth.service';
import { PreferencesService } from './core/preferences/preferences.service';
import { ThemeService } from './core/theme/theme.service';
import { SrTitleStrategy } from './core/title/title-strategy';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes, withComponentInputBinding()),
    { provide: TitleStrategy, useClass: SrTitleStrategy },
    // apiInterceptor first (outermost): the auth interceptor added after it still sees the raw 401.
    provideHttpClient(withFetch(), withInterceptors([apiInterceptor, authInterceptor])),
    // Apply the stored theme before the first screen renders (no flash of the wrong theme).
    provideAppInitializer(() => {
      inject(ThemeService);
    }),
    // Read the account's settings after every sign-in (M1-S5).
    provideAppInitializer(() => {
      inject(PreferencesService);
    }),
    // Bring back a remembered session before the first route is guarded.
    provideAppInitializer(() => inject(AuthService).restore()),
  ],
};
