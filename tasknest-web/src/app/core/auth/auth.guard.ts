import { CanActivateFn } from '@angular/router';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { TokenService } from './token.service';

/** Token varsa geçiş izni verir, yoksa login'e yönlendirir. */
export const authGuard: CanActivateFn = () => {
  const tokenService = inject(TokenService);
  const router       = inject(Router);

  if (tokenService.getAccessToken()) {
    return true;
  }
  return router.createUrlTree(['/auth/login']);
};

/** Token varsa dashboard'a yönlendirir (auth sayfaları için). */
export const redirectIfAuthenticated: CanActivateFn = () => {
  const tokenService = inject(TokenService);
  const router       = inject(Router);

  if (tokenService.getAccessToken()) {
    return router.createUrlTree(['/dashboard']);
  }
  return true;
};
