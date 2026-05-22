import {
  ChangeDetectionStrategy, Component, DestroyRef,
  OnInit, inject, signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { LucideCheckSquare, LucideSquare } from '@lucide/angular';
import { ApiConfig } from '../../../core/http/api-config';
import { PageHeaderComponent } from '../../../shared/components/page-header/page-header.component';
import { AvatarComponent } from '../../../shared/components/avatar/avatar.component';
import { TimeAgoPipe } from '../../../shared/pipes/time-ago.pipe';
import { TaskDto, PagedResult } from '../../../shared/types/api-types';

const PRIORITY_LABELS: Record<string, string> = {
  Low: 'Düşük', Normal: 'Normal', High: 'Yüksek', Urgent: 'Kritik',
};

@Component({
  selector: 'tn-my-tasks-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, PageHeaderComponent, AvatarComponent, TimeAgoPipe, LucideCheckSquare, LucideSquare],
  template: `
    <tn-page-header title="Görevlerim" />

    <!-- Filtreler -->
    <div class="filter-row">
      <div class="btn-group">
        @for (s of statusOptions; track s.value) {
          <button class="filter-btn" [class.active]="statusFilter() === s.value"
                  (click)="setStatus(s.value)">{{ s.label }}</button>
        }
      </div>
      <select class="input filter-select" [(ngModel)]="priorityFilter" (change)="load()">
        <option value="">Tüm öncelikler</option>
        <option value="Low">Düşük</option>
        <option value="Normal">Normal</option>
        <option value="High">Yüksek</option>
        <option value="Urgent">Kritik</option>
      </select>
    </div>

    <!-- Loading -->
    @if (loading()) {
      @for (_ of [1,2,3,4,5]; track $index) {
        <div class="skeleton" style="height:52px;margin-bottom:4px;"></div>
      }
    } @else if (!tasks().length) {
      <div class="empty-state" style="padding:40px 0;">
        <div class="empty-state-icon">
          <svg lucideCheckSquare [size]="40" />
        </div>
        <h3 class="empty-state-title">
          {{ statusFilter() === 'open' ? 'Açık görevin yok' : 'Görev bulunamadı' }}
        </h3>
        <p class="empty-state-description">
          Sana atanan görevler burada görünür.
        </p>
      </div>
    } @else {
      <table class="table">
        <thead>
          <tr>
            <th style="width:32px;"></th>
            <th>Görev</th>
            <th>Öncelik</th>
            <th>Atanan</th>
            <th>Bitiş</th>
          </tr>
        </thead>
        <tbody>
          @for (task of tasks(); track task.id) {
            <tr>
              <td>
                @if (task.isCompleted) {
                  <svg lucideCheckSquare [size]="16" style="color:var(--success);" />
                } @else {
                  <svg lucideSquare [size]="16" style="color:var(--text-tertiary);" />
                }
              </td>
              <td>
                <span class="task-title" [class.completed-task]="task.isCompleted">
                  {{ task.title }}
                </span>
              </td>
              <td>
                <span class="badge" [class]="priorityBadge(task.priority)">
                  {{ PRIORITY_LABELS[task.priority] ?? task.priority }}
                </span>
              </td>
              <td>
                @if (task.assignees.length) {
                  <div style="display:flex;align-items:center;gap:4px;flex-wrap:wrap;">
                    @for (a of task.assignees.slice(0, 3); track a.userId) {
                      <tn-avatar [user]="a" [size]="22" style="flex-shrink:0;" />
                    }
                    <span style="font-size:12px;color:var(--text-secondary);">
                      {{ task.assignees[0].firstName }}
                      @if (task.assignees.length > 1) {
                        <span style="color:var(--text-tertiary);"> +{{ task.assignees.length - 1 }}</span>
                      }
                    </span>
                  </div>
                } @else {
                  <span style="font-size:12px;color:var(--text-tertiary);">—</span>
                }
              </td>
              <td style="font-size:12px;" [class.text-danger]="isOverdue(task)">
                {{ task.dueDate ? (task.dueDate | timeAgo) : '—' }}
              </td>
            </tr>
          }
        </tbody>
      </table>

      <!-- Pagination -->
      @if (totalPages() > 1) {
        <div style="display:flex;gap:8px;justify-content:center;margin-top:var(--space-4);">
          <button class="btn btn-secondary btn-sm" [disabled]="page() === 1" (click)="setPage(page() - 1)">‹</button>
          <span style="font-size:13px;color:var(--text-secondary);line-height:30px;">
            {{ page() }} / {{ totalPages() }}
          </span>
          <button class="btn btn-secondary btn-sm" [disabled]="page() === totalPages()" (click)="setPage(page() + 1)">›</button>
        </div>
      }
    }
  `,
  styles: [`
    .filter-row { display:flex; gap:var(--space-3); align-items:center; margin-bottom:var(--space-4); flex-wrap:wrap; }
    .btn-group { display:flex; border:1px solid var(--border-default); border-radius:var(--radius-md); overflow:hidden; }
    .filter-btn {
      padding:6px 14px; font-size:13px; font-weight:500;
      border:none; background:var(--bg-card); color:var(--text-secondary); cursor:pointer;
      border-right:1px solid var(--border-default); transition:background 120ms, color 120ms;
      &:last-child { border-right:none; }
      &:hover { background:var(--bg-subtle); color:var(--text-primary); }
      &.active { background:var(--text-primary); color:var(--text-inverse); }
    }
    .filter-select { width:auto; min-width:140px; }
    .task-title { font-size:13px; font-weight:500; color:var(--text-primary); }
    .completed-task { text-decoration:line-through; color:var(--text-tertiary); }
    .text-danger { color:var(--danger); }
  `],
})
export class MyTasksPage implements OnInit {
  private http       = inject(HttpClient);
  private api        = inject(ApiConfig);
  private destroyRef = inject(DestroyRef);

  protected tasks       = signal<TaskDto[]>([]);
  protected loading     = signal(true);
  protected statusFilter = signal<'open' | 'completed' | 'all'>('open');
  protected page        = signal(1);
  protected totalPages  = signal(1);
  protected priorityFilter = '';

  protected readonly statusOptions = [
    { value: 'open', label: 'Açık' },
    { value: 'completed', label: 'Tamamlanan' },
    { value: 'all', label: 'Tümü' },
  ] as const;

  protected readonly PRIORITY_LABELS = PRIORITY_LABELS;

  ngOnInit(): void { this.load(); }

  protected setStatus(s: 'open' | 'completed' | 'all'): void {
    this.statusFilter.set(s);
    this.page.set(1);
    this.load();
  }

  protected setPage(p: number): void {
    this.page.set(p);
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    const params = new URLSearchParams({
      status: this.statusFilter(),
      page: String(this.page()),
      pageSize: '20',
    });
    if (this.priorityFilter) params.set('priority', this.priorityFilter);

    this.http.get<PagedResult<TaskDto>>(`${this.api.baseUrl}/api/tasks/my-tasks?${params}`)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: r => { this.tasks.set(r.items); this.totalPages.set(r.totalPages); this.loading.set(false); },
        error: () => this.loading.set(false),
      });
  }

  protected isOverdue(task: TaskDto): boolean {
    return !task.isCompleted && !!task.dueDate && new Date(task.dueDate) < new Date();
  }

  protected priorityBadge(priority: string): string {
    const map: Record<string, string> = {
      Urgent: 'badge-danger', High: 'badge-warning', Normal: '', Low: '',
    };
    return map[priority] ?? '';
  }
}
