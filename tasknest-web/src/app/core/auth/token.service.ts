import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, throwError, tap } from 'rxjs';
import { ApiConfig } from '../http/api-config';
import { AuthResult } from '../../shared/types/api-types';

/** JWT ve refresh token yönetimi. sessionStorage tabanlı (MVP). */
@Injectable({ providedIn: 'root' })
export class TokenService {
  private readonly ACCESS_KEY  = 'tn_access_token';
  private readonly REFRESH_KEY = 'tn_refresh_token';

  private http = (() => {
    // Lazy inject to avoid circular dependency with AuthService
    let _http: HttpClient | null = null;
    return () => _http ?? ((() => {
      // Will be set in setHttp()
    })(), _http as unknown as HttpClient);
  })();

  constructor(private readonly _http: HttpClient, private readonly api: ApiConfig) {}

  getAccessToken(): string | null {
    return sessionStorage.getItem(this.ACCESS_KEY);
  }

  getRefreshToken(): string | null {
    return sessionStorage.getItem(this.REFRESH_KEY);
  }

  setTokens(accessToken: string, refreshToken: string): void {
    sessionStorage.setItem(this.ACCESS_KEY, accessToken);
    sessionStorage.setItem(this.REFRESH_KEY, refreshToken);
  }

  clear(): void {
    sessionStorage.removeItem(this.ACCESS_KEY);
    sessionStorage.removeItem(this.REFRESH_KEY);
  }

  /** 401 durumunda interceptor tarafından çağrılır. */
  refresh(): Observable<AuthResult> {
    const refreshToken = this.getRefreshToken();
    if (!refreshToken) {
      return throwError(() => new Error('Refresh token bulunamadı.'));
    }
    return this._http
      .post<AuthResult>(`${this.api.baseUrl}/api/auth/refresh`, { refreshToken })
      .pipe(tap(res => this.setTokens(res.accessToken, res.refreshToken)));
  }
}
