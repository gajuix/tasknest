import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Sayfa başlığı + aksiyonlar için standart header. ng-content ile aksiyon butonu enjekte edilir. */
@Component({
  selector: 'tn-page-header',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="ph-root">
      <div>
        <h1 class="ph-title">{{ title() }}</h1>
        @if (subtitle()) {
          <p class="ph-subtitle">{{ subtitle() }}</p>
        }
      </div>
      <div class="ph-actions">
        <ng-content />
      </div>
    </div>
  `,
  styles: [`
    .ph-root {
      display: flex;
      align-items: flex-start;
      justify-content: space-between;
      padding-bottom: var(--space-6);
      border-bottom: 1px solid var(--border-default);
      margin-bottom: var(--space-6);
    }

    .ph-title {
      font-size: var(--text-2xl);
      font-weight: 600;
      color: var(--text-primary);
      letter-spacing: -0.01em;
      margin: 0;
    }

    .ph-subtitle {
      font-size: var(--text-sm);
      color: var(--text-secondary);
      margin: var(--space-1) 0 0;
    }

    .ph-actions {
      display: flex;
      align-items: center;
      gap: var(--space-2);
      flex-shrink: 0;
    }
  `],
})
export class PageHeaderComponent {
  title    = input.required<string>();
  subtitle = input<string | null>(null);
}
