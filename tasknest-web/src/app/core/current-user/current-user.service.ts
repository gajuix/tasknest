import { Injectable } from '@angular/core';
import { BehaviorSubject, map } from 'rxjs';
import { UserInfo } from '../../shared/types/api-types';
import { TenantRole } from '../../shared/types/enums';

/**
 * Giriş yapmış kullanıcının anlık durumunu tutar.
 * Tüm component'ler bu servisten kullanıcı bilgisini okur.
 */
@Injectable({ providedIn: 'root' })
export class CurrentUserService {
  private readonly _user$ = new BehaviorSubject<UserInfo | null>(null);

  readonly user$            = this._user$.asObservable();
  readonly isAuthenticated$ = this._user$.pipe(map(u => u !== null));
  readonly tenantId$        = this._user$.pipe(map(u => u?.tenantId ?? null));
  readonly role$            = this._user$.pipe(map(u => u?.tenantRole ?? null));

  get currentUser(): UserInfo | null {
    return this._user$.value;
  }

  setUser(user: UserInfo | null): void {
    this._user$.next(user);
  }

  hasRole(role: TenantRole): boolean {
    return this._user$.value?.tenantRole === role;
  }

  hasAnyRole(roles: TenantRole[]): boolean {
    const current = this._user$.value?.tenantRole;
    return current !== undefined && roles.includes(current);
  }
}
