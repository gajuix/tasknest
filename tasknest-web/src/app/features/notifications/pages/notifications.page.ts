import { ChangeDetectionStrategy, Component } from '@angular/core';

/** Placeholder — DUR 16'da tam implementasyon. */
@Component({
  selector: 'tn-notifications-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1 class="page-title">Bildirimler</h1>
    <p class="page-subtitle">Bildirim listesi DUR 16'da eklenecek.</p>
  `,
})
export class NotificationsPage {}
