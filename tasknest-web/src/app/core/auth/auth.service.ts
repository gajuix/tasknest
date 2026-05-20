import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap, of } from 'rxjs';
import { ApiConfig } from '../http/api-config';
import { TokenService } from './token.service';
import { CurrentUserService } from '../current-user/current-user.service';
import {
  LoginRequest,
  RegisterTenantRequest,
  AcceptInvitationRequest,
  AuthResult,
  RegisterTenantResult,
  UserInfo,
  InvitationDetails,
} from '../../shared/types/api-types';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly api  = inject(ApiConfig);
  private readonly tokenService = inject(TokenService);
  private readonly currentUser  = inject(CurrentUserService);

  login(dto: LoginRequest): Observable<AuthResult> {
    return this.http.post<AuthResult>(`${this.api.baseUrl}/api/auth/login`, dto).pipe(
      tap(res => {
        this.tokenService.setTokens(res.accessToken, res.refreshToken);
        this.currentUser.setUser(res.user);
      })
    );
  }

  registerTenant(dto: RegisterTenantRequest): Observable<RegisterTenantResult> {
    return this.http
      .post<RegisterTenantResult>(`${this.api.baseUrl}/api/auth/register-tenant`, dto)
      .pipe(
        tap(res => {
          this.tokenService.setTokens(res.accessToken, res.refreshToken);
          this.currentUser.setUser(res.user);
        })
      );
  }

  acceptInvitation(dto: AcceptInvitationRequest): Observable<AuthResult> {
    return this.http
      .post<AuthResult>(`${this.api.baseUrl}/api/auth/accept-invitation`, dto)
      .pipe(
        tap(res => {
          this.tokenService.setTokens(res.accessToken, res.refreshToken);
          this.currentUser.setUser(res.user);
        })
      );
  }

  getInvitationDetails(token: string): Observable<InvitationDetails> {
    return this.http.get<InvitationDetails>(
      `${this.api.baseUrl}/api/auth/invitation/${token}`
    );
  }

  logout(): Observable<void> {
    return this.http
      .post<void>(`${this.api.baseUrl}/api/auth/logout`, {})
      .pipe(
        tap(() => {
          this.tokenService.clear();
          this.currentUser.setUser(null);
        })
      );
  }

  /**
   * Sayfa yenilendiğinde token varsa kullanıcı bilgisini yükler.
   * /api/auth/me endpoint'i yoksa hata yakalanır; kullanıcı re-login gerektirir.
   */
  loadCurrentUser(): Observable<UserInfo> {
    return this.http
      .get<UserInfo>(`${this.api.baseUrl}/api/auth/me`)
      .pipe(tap(user => this.currentUser.setUser(user)));
  }
}
