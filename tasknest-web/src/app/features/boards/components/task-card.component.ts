import {
  ChangeDetectionStrategy, Component, computed, input, output,
} from '@angular/core';
import { LucideCalendar, LucideCheckSquare, LucideMessageSquare } from '@lucide/angular';
import { AvatarComponent } from '../../../shared/components/avatar/avatar.component';
import { TaskDto } from '../../../shared/types/api-types';

@Component({
  selector: 'tn-task-card',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AvatarComponent, LucideCalendar, LucideCheckSquare, LucideMessageSquare],
  template: `
    <div
      class="task-card"
      [class.is-completed]="task().isCompleted"
      role="button"
      tabindex="0"
      (click)="taskClick.emit(task().id)"
      (keydown.enter)="taskClick.emit(task().id)"
    >
      <!-- Etiketler -->
      @if (task().labels.length) {
        <div class="tc-labels">
          @for (label of task().labels; track label.id) {
            <span class="tc-label" [style.background]="label.color + '33'"
                  [style.color]="label.color" [style.border-color]="label.color + '66'">
              {{ label.name }}
            </span>
          }
        </div>
      }

      <!-- Başlık -->
      <h4 class="tc-title" [class.strikethrough]="task().isCompleted">{{ task().title }}</h4>

      <!-- Meta -->
      <div class="tc-meta">
        @if (task().dueDate) {
          <span class="tc-meta-item" [class.tc-overdue]="isOverdue()">
            <svg lucideCalendar [size]="12" />
            {{ dueDateLabel() }}
          </span>
        }

        @if (task().subtaskCount > 0) {
          <span class="tc-meta-item">
            <svg lucideCheckSquare [size]="12" />
            {{ task().completedSubtaskCount }}/{{ task().subtaskCount }}
          </span>
        }

        @if (task().commentCount > 0) {
          <span class="tc-meta-item">
            <svg lucideMessageSquare [size]="12" />
            {{ task().commentCount }}
          </span>
        }

        <!-- Sağa hizalı: atanan kullanıcı -->
        @if (task().assignee) {
          <tn-avatar [user]="task().assignee!" [size]="20" class="tc-assignee" />
        }
      </div>
    </div>
  `,
  styles: [`
    .task-card {
      background: var(--bg-card);
      border: 1px solid var(--border-default);
      border-radius: var(--radius-md);
      padding: var(--space-3);
      cursor: pointer;
      display: flex;
      flex-direction: column;
      gap: var(--space-2);
      transition: background 120ms ease;
      user-select: none;

      &:hover { background: var(--bg-subtle); }
      &:focus-visible { outline: 2px solid var(--accent); outline-offset: 1px; }
      &.is-completed { opacity: 0.6; }
    }

    /* Drag preview / placeholder */
    :host(.cdk-drag-preview) .task-card {
      box-shadow: var(--shadow-lg);
      transform: rotate(1.5deg);
    }

    :host(.cdk-drag-placeholder) .task-card {
      opacity: 0.35;
      background: var(--bg-muted);
      border-style: dashed;
    }

    .tc-labels {
      display: flex;
      gap: 4px;
      flex-wrap: wrap;
    }

    .tc-label {
      font-size: 11px;
      font-weight: 500;
      padding: 1px 6px;
      border-radius: var(--radius-sm);
      border: 1px solid;
    }

    .tc-title {
      font-size: 13px;
      font-weight: 500;
      color: var(--text-primary);
      margin: 0;
      line-height: 1.4;
      word-break: break-word;
    }

    .strikethrough {
      text-decoration: line-through;
      color: var(--text-tertiary);
    }

    .tc-meta {
      display: flex;
      align-items: center;
      gap: var(--space-2);
      flex-wrap: wrap;
    }

    .tc-meta-item {
      display: flex;
      align-items: center;
      gap: 3px;
      font-size: 11px;
      color: var(--text-tertiary);
    }

    .tc-overdue { color: var(--danger); }
    .tc-assignee { margin-left: auto; flex-shrink: 0; }
  `],
})
export class TaskCardComponent {
  task      = input.required<TaskDto>();
  taskClick = output<string>();

  protected isOverdue = computed(() => {
    const due = this.task().dueDate;
    return due ? new Date(due) < new Date() : false;
  });

  protected dueDateLabel = computed(() => {
    const due = this.task().dueDate;
    if (!due) return '';
    return new Date(due).toLocaleDateString('tr-TR', { day: 'numeric', month: 'short' });
  });
}
