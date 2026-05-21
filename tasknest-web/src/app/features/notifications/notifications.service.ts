import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, Observable, interval, switchMap, catchError, of, tap } from 'rxjs';
import { ApiConfig } from '../../core/http/api-config';
import { NotificationDto, NotificationUnreadCountDto, PagedResult } from '../../shared/types/api-types';

@Injectable({ providedIn: 'root' })
export class NotificationsService {
  private readonly http = inject(HttpClient);
  private readonly api  = inject(ApiConfig);

  private readonly _unreadCount$      = new BehaviorSubject<number>(0);
  private readonly _notifications$    = new BehaviorSubject<NotificationDto[]>([]);

  readonly unreadCount$   = this._unreadCount$.asObservable();
  readonly notifications$ = this._notifications$.asObservable();

  loadUnreadCount(): Observable<NotificationUnreadCountDto | number> {
    return this.http
      .get<NotificationUnreadCountDto | number>(`${this.api.baseUrl}/api/notifications/unread-count`)
      .pipe(
        tap(res => {
          const count = typeof res === 'number' ? res : (res as NotificationUnreadCountDto).count;
          this._unreadCount$.next(count);
        }),
        catchError(() => of(0))
      );
  }

  loadRecent(page = 1, pageSize = 10): Observable<PagedResult<NotificationDto>> {
    return this.http
      .get<PagedResult<NotificationDto>>(
        `${this.api.baseUrl}/api/notifications?page=${page}&pageSize=${pageSize}`
      )
      .pipe(
        tap(result => {
          if (page === 1) this._notifications$.next(result.items);
          else this._notifications$.next([...this._notifications$.value, ...result.items]);
        }),
        catchError(() => of({ items: [], totalCount: 0, page, pageSize, totalPages: 0 }))
      );
  }

  markRead(id: string): Observable<void> {
    return this.http.patch<void>(`${this.api.baseUrl}/api/notifications/${id}/read`, {}).pipe(
      tap(() => {
        this._notifications$.next(
          this._notifications$.value.map(n => n.id === id ? { ...n, isRead: true } : n)
        );
        const unread = this._notifications$.value.filter(n => !n.isRead).length;
        this._unreadCount$.next(Math.max(0, unread));
      })
    );
  }

  markAllRead(): Observable<void> {
    return this.http.patch<void>(`${this.api.baseUrl}/api/notifications/mark-all-read`, {}).pipe(
      tap(() => {
        this._notifications$.next(this._notifications$.value.map(n => ({ ...n, isRead: true })));
        this._unreadCount$.next(0);
      })
    );
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.api.baseUrl}/api/notifications/${id}`).pipe(
      tap(() => {
        const updated = this._notifications$.value.filter(n => n.id !== id);
        this._notifications$.next(updated);
        this._unreadCount$.next(updated.filter(n => !n.isRead).length);
      })
    );
  }

  /** 60 saniyede bir unread count yenile (App yüklenince çağrılır). */
  startPolling(): void {
    this.loadUnreadCount().subscribe();
    interval(60_000).pipe(
      switchMap(() => this.loadUnreadCount().pipe(catchError(() => of(null))))
    ).subscribe();
  }
}
