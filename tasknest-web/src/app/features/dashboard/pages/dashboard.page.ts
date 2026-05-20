import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { CurrentUserService } from '../../../core/current-user/current-user.service';
import { AsyncPipe } from '@angular/common';

/** Dashboard placeholder — DUR 14'te içerik doldurulacak. */
@Component({
  selector: 'tn-dashboard-page',
  standalone: true,
  imports: [AsyncPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page-header">
      <div>
        <h1 class="page-title">
          @if (currentUser.user$ | async; as user) {
            Merhaba, {{ user.firstName }}
          } @else {
            Gösterge Paneli
          }
        </h1>
        <p class="page-subtitle">Hoş geldin. Workspace ve projeler DUR 14'te gelecek.</p>
      </div>
    </div>

    <div class="empty-state" style="margin-top: 40px;">
      <div class="empty-state-icon">
        <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" stroke-width="1.5" stroke="currentColor">
          <path stroke-linecap="round" stroke-linejoin="round"
            d="M3.75 6A2.25 2.25 0 0 1 6 3.75h2.25A2.25 2.25 0 0 1 10.5 6v2.25a2.25 2.25 0 0 1-2.25 2.25H6a2.25 2.25 0 0 1-2.25-2.25V6ZM3.75 15.75A2.25 2.25 0 0 1 6 13.5h2.25a2.25 2.25 0 0 1 2.25 2.25V18a2.25 2.25 0 0 1-2.25 2.25H6A2.25 2.25 0 0 1 3.75 18v-2.25ZM13.5 6a2.25 2.25 0 0 1 2.25-2.25H18A2.25 2.25 0 0 1 20.25 6v2.25A2.25 2.25 0 0 1 18 10.5h-2.25a2.25 2.25 0 0 1-2.25-2.25V6ZM13.5 15.75a2.25 2.25 0 0 1 2.25-2.25H18a2.25 2.25 0 0 1 2.25 2.25V18A2.25 2.25 0 0 1 18 20.25h-2.25A2.25 2.25 0 0 1 13.5 18v-2.25Z" />
        </svg>
      </div>
      <h3 class="empty-state-title">Workspace ve projeler hazırlanıyor</h3>
      <p class="empty-state-description">
        Auth flow tamamlandı. Sonraki aşamada workspace, proje ve board'lar eklenecek.
      </p>
    </div>
  `,
})
export class DashboardPage {
  protected readonly currentUser = inject(CurrentUserService);
}
