import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, Observable, tap } from 'rxjs';
import { ApiConfig } from '../../core/http/api-config';
import { TimeEntryDto, StartTimeEntryDto, TimeEntrySummaryDto } from '../../shared/types/api-types';

@Injectable({ providedIn: 'root' })
export class TimeEntryService {
  private readonly http = inject(HttpClient);
  private readonly api  = inject(ApiConfig);

  private readonly _running$ = new BehaviorSubject<TimeEntryDto | null>(null);
  readonly running$ = this._running$.asObservable();

  get running(): TimeEntryDto | null { return this._running$.value; }

  loadRunning(): Observable<TimeEntryDto | null> {
    return this.http.get<TimeEntryDto | null>(`${this.api.baseUrl}/api/time-entries/running`).pipe(
      tap(e => this._running$.next(e))
    );
  }

  getByTask(taskId: string, page = 1, pageSize = 10): Observable<TimeEntrySummaryDto> {
    return this.http.get<TimeEntrySummaryDto>(
      `${this.api.baseUrl}/api/time-entries/by-task/${taskId}?page=${page}&pageSize=${pageSize}`
    );
  }

  start(dto: StartTimeEntryDto): Observable<TimeEntryDto> {
    return this.http.post<TimeEntryDto>(`${this.api.baseUrl}/api/time-entries/start`, dto).pipe(
      tap(e => this._running$.next(e))
    );
  }

  stop(id: string): Observable<TimeEntryDto> {
    return this.http.post<TimeEntryDto>(`${this.api.baseUrl}/api/time-entries/${id}/stop`, {}).pipe(
      tap(() => this._running$.next(null))
    );
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.api.baseUrl}/api/time-entries/${id}`);
  }
}
