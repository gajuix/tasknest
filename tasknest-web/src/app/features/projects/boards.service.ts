import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ApiConfig } from '../../core/http/api-config';
import { BoardDto, CreateBoardDto } from '../../shared/types/api-types';

/** Minimal boards servisi — DUR 15'te BehaviorSubject + real-time ile genişletilecek. */
@Injectable({ providedIn: 'root' })
export class BoardsService {
  private readonly http = inject(HttpClient);
  private readonly api  = inject(ApiConfig);

  loadByProject(projectId: string): Observable<BoardDto[]> {
    return this.http.get<BoardDto[]>(
      `${this.api.baseUrl}/api/boards/by-project/${projectId}`
    );
  }

  create(dto: CreateBoardDto): Observable<BoardDto> {
    return this.http.post<BoardDto>(`${this.api.baseUrl}/api/boards`, dto);
  }
}
