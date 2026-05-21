import {
  APP_INITIALIZER,
  ApplicationConfig,
  importProvidersFrom,
  provideBrowserGlobalErrorListeners,
  provideZoneChangeDetection,
} from '@angular/core';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideAnimations } from '@angular/platform-browser/animations';
import { MatDialogModule } from '@angular/material/dialog';
import { catchError, of } from 'rxjs';

import { routes } from './app.routes';
import { authInterceptor } from './core/auth/auth.interceptor';
import { errorHandlerInterceptor } from './core/http/error-handler.interceptor';
import { AuthService } from './core/auth/auth.service';
import { TokenService } from './core/auth/token.service';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideZoneChangeDetection({ eventCoalescing: true }),
    provideRouter(routes, withComponentInputBinding()),
    provideAnimations(),
    importProvidersFrom(MatDialogModule),
    provideHttpClient(
      withInterceptors([authInterceptor, errorHandlerInterceptor])
    ),

    // Sayfa yenilendiğinde token varsa kullanıcı bilgisini yükle
    {
      provide: APP_INITIALIZER,
      multi: true,
      useFactory: (auth: AuthService, token: TokenService) => () => {
        if (token.getAccessToken()) {
          return auth.loadCurrentUser().pipe(catchError(() => of(null))).toPromise();
        }
        return Promise.resolve();
      },
      deps: [AuthService, TokenService],
    },
  ],
};
