import { ChangeDetectionStrategy, Component, inject, input, output } from '@angular/core';
import { Router } from '@angular/router';
import { AvatarComponent } from '../../../shared/components/avatar/avatar.component';
import { TimeAgoPipe } from '../../../shared/pipes/time-ago.pipe';
import { NotificationsService } from '../notifications.service';
import { NotificationDto } from '../../../shared/types/api-types';

@Component({
  selector: 'tn-notification-item',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AvatarComponent, TimeAgoPipe],
  template: `
    <div class="notif-item" [class.unread]="!n().isRead" (click)="onClick()">
      <div class="notif-avatar">
        <tn-avatar
          [user]="n().actorFirstName
            ? { firstName: n().actorFirstName!, lastName: n().actorLastName!, avatarUrl: n().actorAvatarUrl! }
            : null"
          [size]="32"
        />
        @if (!n().isRead) { <span class="unread-dot"></span> }
      </div>
      <div class="notif-content">
        <p class="notif-title">{{ n().title }}</p>
        @if (n().body) {
          <p class="notif-body">{{ n().body }}</p>
        }
        <span class="notif-time">{{ n().createdAt | timeAgo }}</span>
      </div>
    </div>
  `,
  styles: [`
    .notif-item {
      display: flex;
      gap: var(--space-2);
      padding: var(--space-3);
      cursor: pointer;
      transition: background 120ms;
      &:hover { background: var(--bg-subtle); }
      &.unread { background: var(--accent-subtle); &:hover { background: var(--accent-border); } }
    }

    .notif-avatar { position: relative; flex-shrink: 0; }

    .unread-dot {
      position: absolute;
      bottom: 0; right: 0;
      width: 8px; height: 8px;
      border-radius: 50%;
      background: var(--accent);
      border: 2px solid var(--bg-card);
    }

    .notif-content { flex: 1; min-width: 0; }

    .notif-title {
      font-size: 13px; font-weight: 500; color: var(--text-primary);
      margin: 0 0 2px;
      overflow: hidden; text-overflow: ellipsis; white-space: nowrap;
    }

    .notif-body {
      font-size: 12px; color: var(--text-secondary);
      margin: 0 0 2px;
      overflow: hidden;
      display: -webkit-box; -webkit-line-clamp: 2; -webkit-box-orient: vertical;
    }

    .notif-time { font-size: 11px; color: var(--text-tertiary); }
  `],
})
export class NotificationItemComponent {
  n      = input.required<NotificationDto>();
  clicked = output<void>();

  private router = inject(Router);
  private svc    = inject(NotificationsService);

  protected onClick(): void {
    if (!this.n().isRead) {
      this.svc.markRead(this.n().id).subscribe();
    }
    if (this.n().link) {
      this.router.navigateByUrl(this.n().link!);
    }
    this.clicked.emit();
  }
}
