import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ApiConfig } from '../../core/http/api-config';
import { SubtaskDto, CreateSubtaskDto, CompleteSubtaskDto } from '../../shared/types/api-types';

@Injectable({ providedIn: 'root' })
export class SubtasksService {
  private readonly http = inject(HttpClient);
  private readonly api  = inject(ApiConfig);

  create(dto: CreateSubtaskDto): Observable<SubtaskDto> {
    return this.http.post<SubtaskDto>(`${this.api.baseUrl}/api/subtasks`, dto);
  }

  update(id: string, title: string): Observable<SubtaskDto> {
    return this.http.put<SubtaskDto>(`${this.api.baseUrl}/api/subtasks/${id}`, { title });
  }

  complete(id: string, dto: CompleteSubtaskDto): Observable<SubtaskDto> {
    return this.http.patch<SubtaskDto>(`${this.api.baseUrl}/api/subtasks/${id}/complete`, dto);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.api.baseUrl}/api/subtasks/${id}`);
  }
}
