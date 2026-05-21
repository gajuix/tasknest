import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpEventType, HttpRequest } from '@angular/common/http';
import { Observable, map, filter } from 'rxjs';
import { ApiConfig } from '../../core/http/api-config';
import { AttachmentUploadResponseDto } from '../../shared/types/api-types';

export interface UploadProgress {
  progress: number;
  result?: AttachmentUploadResponseDto;
}

@Injectable({ providedIn: 'root' })
export class AttachmentsService {
  private readonly http = inject(HttpClient);
  private readonly api  = inject(ApiConfig);

  readonly allowedTypes = [
    'image/jpeg', 'image/png', 'image/gif', 'image/webp',
    'application/pdf',
    'application/vnd.openxmlformats-officedocument.wordprocessingml.document',
    'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',
    'text/plain', 'application/zip',
  ];

  readonly maxBytes = 26_214_400; // 25 MB

  upload(taskItemId: string, file: File): Observable<UploadProgress> {
    const formData = new FormData();
    formData.append('taskItemId', taskItemId);
    formData.append('file', file, file.name);

    const req = new HttpRequest('POST', `${this.api.baseUrl}/api/attachments`, formData, {
      reportProgress: true,
    });

    return this.http.request<AttachmentUploadResponseDto>(req).pipe(
      map(event => {
        if (event.type === HttpEventType.UploadProgress) {
          return { progress: Math.round(100 * (event.loaded / (event.total ?? 1))) };
        }
        if (event.type === HttpEventType.Response) {
          return { progress: 100, result: event.body! };
        }
        return { progress: 0 };
      }),
      filter(e => e.progress > 0),
    );
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.api.baseUrl}/api/attachments/${id}`);
  }
}
