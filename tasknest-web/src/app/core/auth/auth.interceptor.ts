import { HttpInterceptorFn, HttpRequest, HttpHandlerFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, switchMap, throwError } from 'rxjs';
import { Router } from '@angular/router';
import { TokenService } from './token.service';

/**
 * Her istekte JWT ekler. 401 geldiğinde refresh dener;
 * refresh de başarısız olursa login'e yönlendirir.
 */
export const authInterceptor: HttpInterceptorFn = (
  req: HttpRequest<unknown>,
  next: HttpHandlerFn
) => {
  const tokenService = inject(TokenService);
  const router       = inject(Router);

  const token = tokenService.getAccessToken();
  const authReq = token
    ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : req;

  return next(authReq).pipe(
    catchError(error => {
      // Auth endpoint'lerinde refresh döngüsü yaratma
      const isAuthUrl = req.url.includes('/api/auth/');
      if (error.status === 401 && !isAuthUrl) {
        return tokenService.refresh().pipe(
          switchMap(() => {
            const newToken = tokenService.getAccessToken();
            const retried  = req.clone({
              setHeaders: { Authorization: `Bearer ${newToken}` },
            });
            return next(retried);
          }),
          catchError(refreshErr => {
            tokenService.clear();
            router.navigate(['/auth/login']);
            return throwError(() => refreshErr);
          })
        );
      }
      return throwError(() => error);
    })
  );
};
