import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, Observable, tap } from 'rxjs';
import { ApiConfig } from '../../core/http/api-config';
import {
  WorkspaceDto,
  WorkspaceDetailDto,
  CreateWorkspaceDto,
  UpdateWorkspaceDto,
  AddWorkspaceMemberDto,
  UpdateMemberRoleDto,
} from '../../shared/types/api-types';

const CURRENT_WS_KEY = 'tn_current_workspace_id';

@Injectable({ providedIn: 'root' })
export class WorkspacesService {
  private readonly http = inject(HttpClient);
  private readonly api  = inject(ApiConfig);

  private readonly _workspaces$        = new BehaviorSubject<WorkspaceDto[]>([]);
  private readonly _currentWorkspaceId$ = new BehaviorSubject<string | null>(
    sessionStorage.getItem(CURRENT_WS_KEY)
  );
  private readonly _loading$ = new BehaviorSubject<boolean>(false);

  readonly workspaces$         = this._workspaces$.asObservable();
  readonly currentWorkspaceId$ = this._currentWorkspaceId$.asObservable();
  readonly loading$            = this._loading$.asObservable();

  get currentWorkspaceId(): string | null {
    return this._currentWorkspaceId$.value;
  }

  get workspaces(): WorkspaceDto[] {
    return this._workspaces$.value;
  }

  loadAll(): Observable<WorkspaceDto[]> {
    this._loading$.next(true);
    return this.http.get<WorkspaceDto[]>(`${this.api.baseUrl}/api/workspaces`).pipe(
      tap({
        next: list => {
          this._workspaces$.next(list);
          // Kaydedilen workspace hâlâ mevcut değilse ilkini seç
          const saved = this._currentWorkspaceId$.value;
          if (!saved || !list.find(w => w.id === saved)) {
            this.setCurrent(list[0]?.id ?? null);
          }
          this._loading$.next(false);
        },
        error: () => this._loading$.next(false),
      })
    );
  }

  loadOne(id: string): Observable<WorkspaceDetailDto> {
    return this.http.get<WorkspaceDetailDto>(`${this.api.baseUrl}/api/workspaces/${id}`);
  }

  create(dto: CreateWorkspaceDto): Observable<WorkspaceDto> {
    return this.http.post<WorkspaceDto>(`${this.api.baseUrl}/api/workspaces`, dto).pipe(
      tap(created => {
        this._workspaces$.next([...this._workspaces$.value, created]);
        this.setCurrent(created.id);
      })
    );
  }

  update(id: string, dto: UpdateWorkspaceDto): Observable<WorkspaceDto> {
    return this.http.put<WorkspaceDto>(`${this.api.baseUrl}/api/workspaces/${id}`, dto).pipe(
      tap(updated => {
        this._workspaces$.next(
          this._workspaces$.value.map(w => w.id === id ? updated : w)
        );
      })
    );
  }

  delete(id: string, force = false): Observable<void> {
    return this.http
      .delete<void>(`${this.api.baseUrl}/api/workspaces/${id}?force=${force}`)
      .pipe(
        tap(() => {
          const remaining = this._workspaces$.value.filter(w => w.id !== id);
          this._workspaces$.next(remaining);
          if (this._currentWorkspaceId$.value === id) {
            this.setCurrent(remaining[0]?.id ?? null);
          }
        })
      );
  }

  addMember(workspaceId: string, dto: AddWorkspaceMemberDto): Observable<void> {
    return this.http.post<void>(
      `${this.api.baseUrl}/api/workspaces/${workspaceId}/members`, dto
    );
  }

  removeMember(workspaceId: string, userId: string): Observable<void> {
    return this.http.delete<void>(
      `${this.api.baseUrl}/api/workspaces/${workspaceId}/members/${userId}`
    );
  }

  updateMemberRole(workspaceId: string, userId: string, dto: UpdateMemberRoleDto): Observable<void> {
    return this.http.patch<void>(
      `${this.api.baseUrl}/api/workspaces/${workspaceId}/members/${userId}/role`, dto
    );
  }

  setCurrent(id: string | null): void {
    this._currentWorkspaceId$.next(id);
    if (id) sessionStorage.setItem(CURRENT_WS_KEY, id);
    else sessionStorage.removeItem(CURRENT_WS_KEY);
  }
}
