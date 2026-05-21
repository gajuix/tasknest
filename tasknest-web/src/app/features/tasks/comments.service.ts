import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ApiConfig } from '../../core/http/api-config';
import { CommentDto, CreateCommentDto, UpdateCommentDto, PagedResult } from '../../shared/types/api-types';

@Injectable({ providedIn: 'root' })
export class CommentsService {
  private readonly http = inject(HttpClient);
  private readonly api  = inject(ApiConfig);

  getByTask(taskId: string, page = 1, pageSize = 20): Observable<PagedResult<CommentDto>> {
    return this.http.get<PagedResult<CommentDto>>(
      `${this.api.baseUrl}/api/comments/by-task/${taskId}?page=${page}&pageSize=${pageSize}`
    );
  }

  create(dto: CreateCommentDto): Observable<CommentDto> {
    return this.http.post<CommentDto>(`${this.api.baseUrl}/api/comments`, dto);
  }

  update(id: string, dto: UpdateCommentDto): Observable<CommentDto> {
    return this.http.put<CommentDto>(`${this.api.baseUrl}/api/comments/${id}`, dto);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.api.baseUrl}/api/comments/${id}`);
  }
}
