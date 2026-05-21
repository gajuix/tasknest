import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Boş içerik durumu: ikon + başlık + açıklama + opsiyonel CTA. */
@Component({
  selector: 'tn-empty-state',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="empty-state">
      <div class="empty-state-icon">
        <ng-content select="[slot=icon]" />
      </div>
      <h3 class="empty-state-title">{{ title() }}</h3>
      @if (description()) {
        <p class="empty-state-description">{{ description() }}</p>
      }
      <ng-content />
    </div>
  `,
})
export class EmptyStateComponent {
  title       = input.required<string>();
  description = input<string | null>(null);
}
