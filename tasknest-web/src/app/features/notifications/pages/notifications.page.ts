import {
  ChangeDetectionStrategy, Component, DestroyRef, OnInit,
  inject, signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NotificationsService } from '../notifications.service';
import { NotificationItemComponent } from '../components/notification-item.component';
import { PageHeaderComponent } from '../../../shared/components/page-header/page-header.component';
import { NotificationDto } from '../../../shared/types/api-types';

@Component({
  selector: 'tn-notifications-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [PageHeaderComponent, NotificationItemComponent],
  template: `
    <tn-page-header title="Bildirimler">
      @if (unreadCount() > 0) {
        <button class="btn btn-secondary btn-sm" (click)="markAll()">
          Tümünü okundu işaretle
        </button>
      }
    </tn-page-header>

    <!-- Filtre -->
    <div class="filter-row">
      <button class="filter-btn" [class.active]="filter() === 'all'"
              (click)="setFilter('all')">Tümü</button>
      <button class="filter-btn" [class.active]="filter() === 'unread'"
              (click)="setFilter('unread')">
        Okunmamış
        @if (unreadCount() > 0) { <span class="badge badge-info">{{ unreadCount() }}</span> }
      </button>
    </div>

    <!-- Liste -->
    @if (loading()) {
      @for (_ of [1,2,3,4,5]; track $index) {
        <div class="skeleton" style="height:64px;margin-bottom:4px;"></div>
      }
    } @else if (!visible().length) {
      <div style="padding:40px 0;text-align:center;color:var(--text-tertiary);font-size:14px;">
        {{ filter() === 'unread' ? 'Okunmamış bildirim yok.' : 'Henüz bildirim yok.' }}
      </div>
    } @else {
      <div class="notif-list">
        @for (n of visible(); track n.id) {
          <tn-notification-item [n]="n" />
        }
      </div>

      @if (hasMore()) {
        <div style="text-align:center;margin-top:var(--space-4);">
          <button class="btn btn-secondary btn-sm" (click)="loadMore()" [disabled]="loadingMore()">
            {{ loadingMore() ? 'Yükleniyor...' : 'Daha fazla göster' }}
          </button>
        </div>
      }
    }
  `,
  styles: [`
    .filter-row { display: flex; gap: var(--space-2); margin-bottom: var(--space-4); }

    .filter-btn {
      padding: 5px 14px;
      border-radius: var(--radius-full);
      border: 1px solid var(--border-default);
      background: var(--bg-card);
      font-size: 13px;
      font-weight: 500;
      color: var(--text-secondary);
      cursor: pointer;
      display: flex;
      align-items: center;
      gap: 6px;
      transition: background 120ms, color 120ms, border-color 120ms;
      &:hover { border-color: var(--border-strong); color: var(--text-primary); }
      &.active { background: var(--text-primary); color: var(--text-inverse); border-color: var(--text-primary); }
    }

    .notif-list {
      border: 1px solid var(--border-default);
      border-radius: var(--radius-md);
      overflow: hidden;
    }
  `],
})
export class NotificationsPage implements OnInit {
  private svc        = inject(NotificationsService);
  private destroyRef = inject(DestroyRef);

  protected notifications = signal<NotificationDto[]>([]);
  protected filter        = signal<'all' | 'unread'>('all');
  protected loading       = signal(true);
  protected loadingMore   = signal(false);
  protected unreadCount   = signal(0);
  protected currentPage   = 1;
  protected totalPages    = 1;

  protected visible = () =>
    this.filter() === 'unread'
      ? this.notifications().filter(n => !n.isRead)
      : this.notifications();

  protected hasMore = () => this.currentPage < this.totalPages && this.filter() === 'all';

  ngOnInit(): void {
    this.svc.unreadCount$.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(n => this.unreadCount.set(n));

    this.svc.notifications$.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(list => this.notifications.set(list));

    this.svc.loadRecent(1, 20).pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: r => { this.totalPages = r.totalPages; this.currentPage = 1; },
        complete: () => this.loading.set(false),
      });
  }

  protected setFilter(f: 'all' | 'unread'): void { this.filter.set(f); }

  protected markAll(): void { this.svc.markAllRead().subscribe(); }

  protected loadMore(): void {
    this.loadingMore.set(true);
    this.svc.loadRecent(this.currentPage + 1, 20)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: r => { this.currentPage++; this.totalPages = r.totalPages; },
        complete: () => this.loadingMore.set(false),
      });
  }
}
