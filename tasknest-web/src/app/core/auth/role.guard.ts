import { CanActivateFn, Router } from '@angular/router';
import { inject } from '@angular/core';
import { CurrentUserService } from '../current-user/current-user.service';
import { TenantRole } from '../../shared/types/enums';

/** Tenant rolü kontrolü. Yetersiz rolde dashboard'a yönlendirir. */
export const roleGuard = (roles: TenantRole[]): CanActivateFn => () => {
  const currentUser = inject(CurrentUserService);
  const router      = inject(Router);

  if (currentUser.hasAnyRole(roles)) return true;
  return router.createUrlTree(['/dashboard']);
};
