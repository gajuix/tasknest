import {
  ChangeDetectionStrategy, Component, DestroyRef,
  OnInit, inject, signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { LucideBell } from '@lucide/angular';
import { NotificationsService } from '../notifications.service';
import { NotificationItemComponent } from './notification-item.component';
import { ClickOutsideDirective } from '../../../shared/directives/click-outside.directive';
import { NotificationDto } from '../../../shared/types/api-types';

@Component({
  selector: 'tn-notification-bell',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, LucideBell, NotificationItemComponent, ClickOutsideDirective],
  template: `
    <div class="bell-wrap" tnClickOutside (clickOutside)="isOpen.set(false)">
      <!-- Bell butonu -->
      <button class="bell-btn icon-btn" (click)="toggleOpen()" aria-label="Bildirimler">
        <svg lucideBell [size]="18" />
        @if (unreadCount() > 0) {
          <span class="bell-badge">{{ unreadCount() > 99 ? '99+' : unreadCount() }}</span>
        }
      </button>

      <!-- Dropdown panel -->
      @if (isOpen()) {
        <div class="bell-dropdown">
          <div class="bell-header">
            <span class="bell-title">Bildirimler</span>
            @if (unreadCount() > 0) {
              <button class="btn btn-ghost btn-sm" style="font-size:12px;" (click)="markAll()">
                Tümünü oku
              </button>
            }
          </div>

          <div class="bell-list">
            @if (loading()) {
              <div style="padding:20px;text-align:center;font-size:13px;color:var(--text-tertiary)">
                Yükleniyor...
              </div>
            } @else if (!notifications().length) {
              <div style="padding:24px;text-align:center;font-size:13px;color:var(--text-tertiary)">
                Henüz bildirim yok.
              </div>
            } @else {
              @for (n of notifications(); track n.id) {
                <tn-notification-item [n]="n" (clicked)="isOpen.set(false)" />
              }
            }
          </div>

          <div class="bell-footer">
            <a routerLink="/notifications" class="link" style="font-size:13px;"
               (click)="isOpen.set(false)">Tümünü gör →</a>
          </div>
        </div>
      }
    </div>
  `,
  styles: [`
    .bell-wrap { position: relative; }

    .bell-btn { position: relative; }

    .bell-badge {
      position: absolute;
      top: 2px; right: 2px;
      min-width: 16px; height: 16px;
      padding: 0 3px;
      border-radius: var(--radius-full);
      background: var(--danger);
      color: white;
      font-size: 10px;
      font-weight: 600;
      display: flex;
      align-items: center;
      justify-content: center;
    }

    .bell-dropdown {
      position: absolute;
      top: calc(100% + 6px);
      right: 0;
      width: 340px;
      background: var(--bg-card);
      border: 1px solid var(--border-default);
      border-radius: var(--radius-md);
      box-shadow: var(--shadow-md);
      z-index: var(--z-dropdown);
      overflow: hidden;
    }

    .bell-header {
      display: flex;
      align-items: center;
      justify-content: space-between;
      padding: var(--space-3) var(--space-4);
      border-bottom: 1px solid var(--border-default);
    }

    .bell-title { font-size: 14px; font-weight: 600; color: var(--text-primary); }

    .bell-list { max-height: 360px; overflow-y: auto; }

    .bell-footer {
      padding: var(--space-2) var(--space-4);
      border-top: 1px solid var(--border-default);
      text-align: center;
    }
  `],
})
export class NotificationBellComponent implements OnInit {
  private svc        = inject(NotificationsService);
  private destroyRef = inject(DestroyRef);

  protected isOpen        = signal(false);
  protected loading       = signal(false);
  protected unreadCount   = signal(0);
  protected notifications = signal<NotificationDto[]>([]);

  ngOnInit(): void {
    this.svc.unreadCount$.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(n => this.unreadCount.set(n));

    this.svc.notifications$.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(list => this.notifications.set(list));
  }

  protected toggleOpen(): void {
    const opening = !this.isOpen();
    this.isOpen.set(opening);
    if (opening) {
      this.loading.set(true);
      this.svc.loadRecent(1, 10).subscribe({ complete: () => this.loading.set(false) });
    }
  }

  protected markAll(): void {
    this.svc.markAllRead().subscribe();
  }
}
