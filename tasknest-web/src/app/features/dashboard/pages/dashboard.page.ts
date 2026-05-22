import {
  ChangeDetectionStrategy, Component, DestroyRef,
  OnInit, inject, signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { of, catchError } from 'rxjs';
import { HttpClient } from '@angular/common/http';
import { CurrentUserService } from '../../../core/current-user/current-user.service';
import { ApiConfig } from '../../../core/http/api-config';
import { WorkspacesService } from '../../workspaces/workspaces.service';
import { AvatarComponent } from '../../../shared/components/avatar/avatar.component';
import { TimeAgoPipe } from '../../../shared/pipes/time-ago.pipe';
import { TaskDto, ActivityLogDto, PagedResult } from '../../../shared/types/api-types';

@Component({
  selector: 'tn-dashboard-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, AvatarComponent, TimeAgoPipe],
  template: `
    <!-- Page Header -->
    <div style="margin-bottom: var(--space-6);">
      @if (currentUser()) {
        <h1 class="page-title">Merhaba, {{ currentUser()!.firstName }}</h1>
      }
      <p class="page-subtitle">{{ todayLabel }}</p>
    </div>

    <!-- Stats Row -->
    <div class="stats-row">
      <div class="stat-card">
        <div class="stat-value">{{ openTaskCount() }}</div>
        <div class="stat-label">Açık Görevlerim</div>
      </div>
      <div class="stat-card">
        <div class="stat-value">{{ upcomingCount() }}</div>
        <div class="stat-label">Yaklaşan (7 gün)</div>
      </div>
      <div class="stat-card">
        <div class="stat-value">{{ workspaceCount() }}</div>
        <div class="stat-label">Çalışma Alanı</div>
      </div>
    </div>

    <!-- Content Grid -->
    <div class="content-grid">
      <!-- Son Görevlerim -->
      <div>
        <div class="section-header">
          <h2 class="section-title">Son Görevlerim</h2>
          <a routerLink="/tasks/my" class="link" style="font-size: 13px;">Tümünü gör →</a>
        </div>

        @if (tasksLoading()) {
          @for (_ of [1,2,3,4,5]; track $index) {
            <div class="skeleton task-skeleton"></div>
          }
        } @else if (!recentTasks().length) {
          <p style="color: var(--text-tertiary); font-size: 14px; padding: 16px 0;">
            Atanmış görevin yok.
          </p>
        } @else {
          <div class="task-list">
            @for (task of recentTasks(); track task.id) {
              <div class="task-row">
                <div class="task-info">
                  <span class="task-title">{{ task.title }}</span>
                  @if (task.dueDate) {
                    <span class="task-due" [class.overdue]="isOverdue(task.dueDate)">
                      {{ task.dueDate | timeAgo }}
                    </span>
                  }
                </div>
              </div>
            }
          </div>
        }
      </div>

      <!-- Yakın Aktivite -->
      <div>
        <div class="section-header">
          <h2 class="section-title">Yakın Aktivite</h2>
        </div>

        @if (activityLoading()) {
          @for (_ of [1,2,3,4,5]; track $index) {
            <div class="skeleton activity-skeleton"></div>
          }
        } @else if (!activities().length) {
          <p style="color: var(--text-tertiary); font-size: 14px; padding: 16px 0;">
            Henüz aktivite yok.
          </p>
        } @else {
          <div class="activity-list">
            @for (a of activities(); track a.id) {
              <div class="activity-row">
                <tn-avatar
                  [user]="{ firstName: a.actorFirstName, lastName: a.actorLastName, avatarUrl: a.actorAvatarUrl }"
                  [size]="28"
                />
                <div class="activity-body">
                  <span class="activity-text">
                    <strong>{{ a.actorFirstName }} {{ a.actorLastName }}</strong>
                    {{ actionLabel(a.action) }}
                    <em>{{ a.entityType }}</em>
                  </span>
                  <span class="activity-time">{{ a.createdAt | timeAgo }}</span>
                </div>
              </div>
            }
          </div>
        }
      </div>
    </div>
  `,
  styles: [`
    .stats-row {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: var(--space-4);
      margin-bottom: var(--space-8);
    }

    .stat-card {
      padding: var(--space-5);
      border: 1px solid var(--border-default);
      border-radius: var(--radius-md);
    }

    .stat-value {
      font-size: var(--text-3xl);
      font-weight: 600;
      color: var(--text-primary);
      letter-spacing: -0.02em;
      line-height: 1;
      margin-bottom: var(--space-1);
    }

    .stat-label { font-size: 13px; color: var(--text-secondary); }

    .content-grid {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: var(--space-8);
    }

    @media (max-width: 768px) { .content-grid { grid-template-columns: 1fr; } }

    .section-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: var(--space-3);
    }

    .section-title {
      font-size: 15px;
      font-weight: 600;
      color: var(--text-primary);
      margin: 0;
    }

    /* Tasks */
    .task-list { display: flex; flex-direction: column; gap: 2px; }

    .task-row {
      padding: var(--space-2) var(--space-3);
      border-radius: var(--radius-md);
      transition: background 120ms;
      &:hover { background: var(--bg-subtle); }
    }

    .task-info { display: flex; align-items: center; justify-content: space-between; gap: 8px; }
    .task-title { font-size: 13px; color: var(--text-primary); flex: 1; min-width: 0; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
    .task-due { font-size: 12px; color: var(--text-tertiary); flex-shrink: 0; }
    .task-due.overdue { color: var(--danger); }

    .task-skeleton { height: 36px; margin-bottom: 2px; }

    /* Activity */
    .activity-list { display: flex; flex-direction: column; gap: var(--space-3); }

    .activity-row { display: flex; align-items: flex-start; gap: var(--space-2); }

    .activity-body { display: flex; flex-direction: column; gap: 2px; min-width: 0; }

    .activity-text { font-size: 13px; color: var(--text-primary); line-height: 1.4; }

    .activity-time { font-size: 11px; color: var(--text-tertiary); }

    .activity-skeleton { height: 44px; margin-bottom: 4px; }
  `],
})
export class DashboardPage implements OnInit {
  private currentUserSvc    = inject(CurrentUserService);
  private workspacesService = inject(WorkspacesService);
  private http              = inject(HttpClient);
  private api               = inject(ApiConfig);
  private destroyRef        = inject(DestroyRef);

  protected currentUser    = signal<import('../../../shared/types/api-types').UserInfo | null>(null);
  protected recentTasks    = signal<TaskDto[]>([]);
  protected activities     = signal<ActivityLogDto[]>([]);
  protected openTaskCount  = signal(0);
  protected upcomingCount  = signal(0);
  protected workspaceCount = signal(0);
  protected tasksLoading   = signal(true);
  protected activityLoading = signal(true);

  readonly todayLabel = new Date().toLocaleDateString('tr-TR', {
    weekday: 'long', day: 'numeric', month: 'long',
  });

  ngOnInit(): void {
    // Görevleri user$ beklemeden yükle — JWT interceptor sunucu tarafında kullanıcıyı belirler
    this.loadTasks();

    // Kullanıcı bilgisi gelince aktivite yükle ve hoşgeldin mesajını güncelle
    this.currentUserSvc.user$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(u => {
      this.currentUser.set(u);
      if (u && this.activityLoading()) {
        this.loadActivity(u.id);
      }
    });

    this.workspacesService.workspaces$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(list => {
      this.workspaceCount.set(list.length);
    });
  }

  private loadTasks(): void {
    const in7Days = new Date(Date.now() + 7 * 24 * 3600 * 1000).toISOString();

    this.http.get<PagedResult<TaskDto>>(
      `${this.api.baseUrl}/api/tasks/my-tasks?status=open&pageSize=5`
    ).pipe(
      catchError(() => of({ items: [], totalCount: 0, page: 1, pageSize: 5, totalPages: 0 })),
      takeUntilDestroyed(this.destroyRef)
    ).subscribe(tasks => {
      this.recentTasks.set(tasks.items);
      this.openTaskCount.set(tasks.totalCount);
      const upcoming = tasks.items.filter(t =>
        t.dueDate && new Date(t.dueDate) <= new Date(in7Days)
      ).length;
      this.upcomingCount.set(upcoming);
      this.tasksLoading.set(false);
    });
  }

  private loadActivity(userId: string): void {
    this.http.get<PagedResult<ActivityLogDto>>(
      `${this.api.baseUrl}/api/activity/by-user/${userId}?pageSize=10`
    ).pipe(
      catchError(() => of({ items: [], totalCount: 0, page: 1, pageSize: 10, totalPages: 0 })),
      takeUntilDestroyed(this.destroyRef)
    ).subscribe(result => {
      this.activities.set(result.items);
      this.activityLoading.set(false);
    });
  }

  protected isOverdue(dueDate: string): boolean {
    return new Date(dueDate) < new Date();
  }

  protected actionLabel(action: string): string {
    const map: Record<string, string> = {
      Created: 'oluşturdu', Updated: 'güncelledi', Deleted: 'sildi',
      Completed: 'tamamladı', Moved: 'taşıdı', Assigned: 'atadı',
      CommentAdded: 'yorum ekledi', CommentDeleted: 'yorumu sildi',
      LabelAdded: 'etiket ekledi', LabelRemoved: 'etiketi kaldırdı',
    };
    return map[action] ?? action.toLowerCase();
  }
}
