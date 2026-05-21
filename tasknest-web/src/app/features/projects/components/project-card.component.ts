import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ProjectDto } from '../../../shared/types/api-types';

const STATUS_LABELS: Record<string, string> = {
  Active: 'Aktif',
  OnHold: 'Beklemede',
  Completed: 'Tamamlandı',
  Archived: 'Arşivlendi',
};

@Component({
  selector: 'tn-project-card',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink],
  template: `
    <div class="project-card" [routerLink]="['/projects', project().id]" role="button" tabindex="0">
      <div class="pc-header">
        <span class="pc-icon">{{ project().icon || '📋' }}</span>
        <div class="pc-meta">
          <h3 class="pc-name">{{ project().name }}</h3>
          <span class="badge" [class]="statusBadgeClass()">{{ statusLabel() }}</span>
        </div>
      </div>
      @if (project().description) {
        <p class="pc-desc">{{ project().description }}</p>
      }
      <div class="pc-footer">
        <span class="pc-stat">{{ project().boardCount }} board</span>
        <span class="pc-stat">{{ project().memberCount }} üye</span>
      </div>
    </div>
  `,
  styles: [`
    .project-card {
      padding: var(--space-4);
      border: 1px solid var(--border-default);
      border-radius: var(--radius-md);
      cursor: pointer;
      transition: background 120ms;
      display: flex;
      flex-direction: column;
      gap: var(--space-3);

      &:hover { background: var(--bg-subtle); }
    }

    .pc-header { display: flex; align-items: flex-start; gap: var(--space-3); }

    .pc-icon { font-size: 22px; flex-shrink: 0; line-height: 1.2; }

    .pc-meta { flex: 1; min-width: 0; display: flex; flex-direction: column; gap: 4px; }

    .pc-name {
      font-size: var(--text-base);
      font-weight: 600;
      color: var(--text-primary);
      margin: 0;
      overflow: hidden;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .pc-desc {
      font-size: 13px;
      color: var(--text-secondary);
      margin: 0;
      overflow: hidden;
      display: -webkit-box;
      -webkit-line-clamp: 2;
      -webkit-box-orient: vertical;
    }

    .pc-footer { display: flex; gap: var(--space-3); margin-top: auto; }
    .pc-stat { font-size: 12px; color: var(--text-tertiary); }
  `],
})
export class ProjectCardComponent {
  project = input.required<ProjectDto>();

  protected statusLabel(): string {
    return STATUS_LABELS[this.project().status] ?? this.project().status;
  }

  protected statusBadgeClass(): string {
    const map: Record<string, string> = {
      Active: 'badge-info', OnHold: 'badge-warning',
      Completed: 'badge-success', Archived: '',
    };
    return map[this.project().status] ?? '';
  }
}
