import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, Observable, tap } from 'rxjs';
import { ApiConfig } from '../../core/http/api-config';
import {
  UserDto, InviteUserDto, InvitationCreatedDto,
  InvitationDto, UpdateUserProfileDto,
} from '../../shared/types/api-types';

@Injectable({ providedIn: 'root' })
export class UsersService {
  private readonly http = inject(HttpClient);
  private readonly api  = inject(ApiConfig);

  private readonly _users$ = new BehaviorSubject<UserDto[]>([]);
  readonly users$ = this._users$.asObservable();

  loadAll(search?: string): Observable<UserDto[]> {
    const params = search ? `?search=${encodeURIComponent(search)}` : '';
    return this.http.get<UserDto[]>(`${this.api.baseUrl}/api/users${params}`).pipe(
      tap(list => this._users$.next(list))
    );
  }

  getById(id: string): Observable<UserDto> {
    return this.http.get<UserDto>(`${this.api.baseUrl}/api/users/${id}`);
  }

  update(id: string, dto: UpdateUserProfileDto): Observable<UserDto> {
    return this.http.put<UserDto>(`${this.api.baseUrl}/api/users/${id}`, dto);
  }

  invite(dto: InviteUserDto): Observable<InvitationCreatedDto> {
    return this.http.post<InvitationCreatedDto>(`${this.api.baseUrl}/api/users/invite`, dto);
  }

  getInvitations(): Observable<InvitationDto[]> {
    return this.http.get<InvitationDto[]>(`${this.api.baseUrl}/api/users/invitations`);
  }

  resendInvitation(id: string): Observable<void> {
    return this.http.post<void>(`${this.api.baseUrl}/api/users/invitations/${id}/resend`, {});
  }

  cancelInvitation(id: string): Observable<void> {
    return this.http.delete<void>(`${this.api.baseUrl}/api/users/invitations/${id}`);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.api.baseUrl}/api/users/${id}`);
  }
}
