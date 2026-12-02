import { ApplicationConfig, inject, provideAppInitializer, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { routes } from './app.routes';
import { apiInterceptor } from './core/api/api.interceptor';
import { ThemeService } from './core/theme/theme.service';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    // apiInterceptor first (outermost): the auth interceptor added after it still sees the raw 401.
    provideHttpClient(withFetch(), withInterceptors([apiInterceptor])),
    // Apply the stored theme before the first screen renders (no flash of the wrong theme).
    provideAppInitializer(() => {
      inject(ThemeService);
    }),
  ],
};
