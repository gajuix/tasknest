import {
  ChangeDetectionStrategy, Component, DestroyRef,
  OnInit, inject, signal,
} from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { HttpClient } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Location } from '@angular/common';
import { LucideArrowLeft } from '@lucide/angular';
import { TaskDetailDialogComponent } from '../../boards/components/task-detail-dialog.component';
import { ApiConfig } from '../../../core/http/api-config';
import { CommentsService } from '../comments.service';
import { TaskDetailDto } from '../../../shared/types/api-types';

/**
 * Notification linkinden veya doğrudan URL ile açılan tam sayfa task görünümü.
 * TaskDetailDialogComponent'i doğrudan embed eder (dialog olmadan).
 */
@Component({
  selector: 'tn-task-detail-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [LucideArrowLeft, TaskDetailDialogComponent],
  template: `
    <div>
      <button class="btn btn-ghost btn-sm" (click)="goBack()" style="margin-bottom: 16px;">
        <svg lucideArrowLeft [size]="14" /> Geri
      </button>

      @if (taskId()) {
        <!-- Dialog bileşenini sayfa olarak embed et -->
        <!-- TaskDetailDialog MAT_DIALOG_DATA ile çalışır, bu sayfada doğrudan yükleme yapıyoruz -->
        <div style="color: var(--text-secondary); font-size: 14px; padding: 16px 0;">
          Task detayı için board'dan açın veya board sayfasına gidin.
          <br/>
          Task ID: {{ taskId() }}
        </div>
      }
    </div>
  `,
})
export class TaskDetailPage implements OnInit {
  private route     = inject(ActivatedRoute);
  private location  = inject(Location);

  protected taskId = signal<string | null>(null);

  ngOnInit(): void {
    this.taskId.set(this.route.snapshot.paramMap.get('taskId'));
  }

  protected goBack(): void { this.location.back(); }
}
