import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, Observable, tap } from 'rxjs';
import { ApiConfig } from '../../core/http/api-config';
import {
  ProjectDto,
  ProjectDetailDto,
  CreateProjectDto,
  AddProjectMemberDto,
  UpdateMemberRoleDto,
} from '../../shared/types/api-types';

@Injectable({ providedIn: 'root' })
export class ProjectsService {
  private readonly http = inject(HttpClient);
  private readonly api  = inject(ApiConfig);

  private readonly _projectsByWorkspace$ = new BehaviorSubject<Map<string, ProjectDto[]>>(new Map());
  private readonly _loading$ = new BehaviorSubject<boolean>(false);

  readonly loading$ = this._loading$.asObservable();

  getByWorkspace(workspaceId: string): ProjectDto[] {
    return this._projectsByWorkspace$.value.get(workspaceId) ?? [];
  }

  loadByWorkspace(workspaceId: string): Observable<ProjectDto[]> {
    return this.http
      .get<ProjectDto[]>(`${this.api.baseUrl}/api/projects?workspaceId=${workspaceId}`)
      .pipe(
        tap(list => {
          const map = new Map(this._projectsByWorkspace$.value);
          map.set(workspaceId, list);
          this._projectsByWorkspace$.next(map);
        })
      );
  }

  loadOne(id: string): Observable<ProjectDetailDto> {
    return this.http.get<ProjectDetailDto>(`${this.api.baseUrl}/api/projects/${id}`);
  }

  create(dto: CreateProjectDto): Observable<ProjectDto> {
    return this.http.post<ProjectDto>(`${this.api.baseUrl}/api/projects`, dto).pipe(
      tap(created => {
        const map = new Map(this._projectsByWorkspace$.value);
        const existing = map.get(dto.workspaceId) ?? [];
        map.set(dto.workspaceId, [...existing, created]);
        this._projectsByWorkspace$.next(map);
      })
    );
  }

  delete(id: string, workspaceId: string, force = false): Observable<void> {
    return this.http
      .delete<void>(`${this.api.baseUrl}/api/projects/${id}?force=${force}`)
      .pipe(
        tap(() => {
          const map = new Map(this._projectsByWorkspace$.value);
          const existing = map.get(workspaceId) ?? [];
          map.set(workspaceId, existing.filter(p => p.id !== id));
          this._projectsByWorkspace$.next(map);
        })
      );
  }

  addMember(projectId: string, dto: AddProjectMemberDto): Observable<void> {
    return this.http.post<void>(
      `${this.api.baseUrl}/api/projects/${projectId}/members`, dto
    );
  }

  removeMember(projectId: string, userId: string): Observable<void> {
    return this.http.delete<void>(
      `${this.api.baseUrl}/api/projects/${projectId}/members/${userId}`
    );
  }

  updateMemberRole(projectId: string, userId: string, dto: UpdateMemberRoleDto): Observable<void> {
    return this.http.patch<void>(
      `${this.api.baseUrl}/api/projects/${projectId}/members/${userId}/role`, dto
    );
  }
}
