import {
  ChangeDetectionStrategy, Component, inject, input, output, signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { LucidePlus, LucideTrash2 } from '@lucide/angular';
import { SubtasksService } from '../../../features/tasks/subtasks.service';
import { SubtaskDto } from '../../../shared/types/api-types';

@Component({
  selector: 'tn-subtask-list',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, LucidePlus, LucideTrash2],
  template: `
    <div class="subtask-section">
      <div class="subtask-header">
        <span class="section-label">
          Alt görevler
          @if (subtasks().length) {
            <span class="badge">{{ completed() }}/{{ subtasks().length }}</span>
          }
        </span>
      </div>

      <!-- Progress bar -->
      @if (subtasks().length) {
        <div class="subtask-progress">
          <div class="subtask-progress-bar"
               [style.width.%]="progressPct()"></div>
        </div>
      }

      <!-- Liste -->
      <ul class="subtask-list">
        @for (st of subtasks(); track st.id) {
          <li class="subtask-item" [class.done]="st.isCompleted">
            <input
              type="checkbox"
              class="subtask-check"
              [checked]="st.isCompleted"
              (change)="toggle(st)"
            />
            @if (editingId() === st.id) {
              <input
                class="subtask-edit-input"
                [(ngModel)]="editTitle"
                (blur)="saveEdit(st)"
                (keydown.enter)="saveEdit(st)"
                (keydown.escape)="cancelEdit()"
              />
            } @else {
              <span class="subtask-title" (click)="startEdit(st)">{{ st.title }}</span>
            }
            <button class="subtask-delete" (click)="remove(st)" aria-label="Sil">
              <svg lucideTrash2 [size]="12" />
            </button>
          </li>
        }
      </ul>

      <!-- Yeni alt görev -->
      @if (adding()) {
        <div class="subtask-add-form">
          <input
            #addInput
            class="input"
            style="font-size:13px; padding:5px 8px;"
            placeholder="Alt görev başlığı..."
            [(ngModel)]="newTitle"
            (keydown.enter)="submitAdd()"
            (keydown.escape)="adding.set(false)"
          />
          <button class="btn btn-primary btn-sm" (click)="submitAdd()" [disabled]="saving()">Ekle</button>
          <button class="btn btn-ghost btn-sm" (click)="adding.set(false)">İptal</button>
        </div>
      } @else {
        <button class="btn btn-ghost btn-sm subtask-add-btn" (click)="adding.set(true)">
          <svg lucidePlus [size]="13" /> Alt görev ekle
        </button>
      }
    </div>
  `,
  styles: [`
    .subtask-section { display: flex; flex-direction: column; gap: var(--space-2); }

    .subtask-header { display: flex; align-items: center; gap: var(--space-2); }

    .section-label {
      font-size: 12px;
      font-weight: 600;
      text-transform: uppercase;
      letter-spacing: 0.05em;
      color: var(--text-secondary);
      display: flex;
      align-items: center;
      gap: 6px;
    }

    .subtask-progress {
      height: 3px;
      background: var(--bg-muted);
      border-radius: 2px;
      overflow: hidden;
    }

    .subtask-progress-bar {
      height: 100%;
      background: var(--success);
      border-radius: 2px;
      transition: width 200ms ease;
    }

    .subtask-list { list-style: none; padding: 0; margin: 0; display: flex; flex-direction: column; gap: 2px; }

    .subtask-item {
      display: flex;
      align-items: center;
      gap: var(--space-2);
      padding: 4px var(--space-2);
      border-radius: var(--radius-sm);
      transition: background 120ms;

      &:hover { background: var(--bg-subtle); }
      &:hover .subtask-delete { opacity: 1; }
      &.done .subtask-title { text-decoration: line-through; color: var(--text-tertiary); }
    }

    .subtask-check { cursor: pointer; width: 14px; height: 14px; flex-shrink: 0; }

    .subtask-title {
      font-size: 13px;
      color: var(--text-primary);
      flex: 1;
      cursor: pointer;
    }

    .subtask-edit-input {
      flex: 1;
      font-size: 13px;
      padding: 2px 6px;
      border: 1px solid var(--accent);
      border-radius: var(--radius-sm);
      outline: none;
    }

    .subtask-delete {
      opacity: 0;
      background: none;
      border: none;
      cursor: pointer;
      color: var(--text-tertiary);
      padding: 2px;
      transition: opacity 120ms, color 120ms;
      &:hover { color: var(--danger); }
    }

    .subtask-add-form { display: flex; gap: 6px; align-items: center; }
    .subtask-add-btn { font-size: 13px; color: var(--text-tertiary); padding: 4px var(--space-2); }
  `],
})
export class SubtaskListComponent {
  subtasks  = input.required<SubtaskDto[]>();
  taskId    = input.required<string>();
  changed   = output<void>();

  private svc = inject(SubtasksService);

  protected adding    = signal(false);
  protected saving    = signal(false);
  protected editingId = signal<string | null>(null);
  protected newTitle  = '';
  protected editTitle = '';

  protected completed  = () => this.subtasks().filter(s => s.isCompleted).length;
  protected progressPct = () => this.subtasks().length
    ? Math.round((this.completed() / this.subtasks().length) * 100) : 0;

  protected toggle(st: SubtaskDto): void {
    this.svc.complete(st.id, { isCompleted: !st.isCompleted }).subscribe(() => this.changed.emit());
  }

  protected startEdit(st: SubtaskDto): void {
    this.editingId.set(st.id);
    this.editTitle = st.title;
  }

  protected saveEdit(st: SubtaskDto): void {
    if (this.editTitle.trim() && this.editTitle.trim() !== st.title) {
      this.svc.update(st.id, this.editTitle.trim()).subscribe(() => this.changed.emit());
    }
    this.editingId.set(null);
  }

  protected cancelEdit(): void { this.editingId.set(null); }

  protected remove(st: SubtaskDto): void {
    this.svc.delete(st.id).subscribe(() => this.changed.emit());
  }

  protected submitAdd(): void {
    const t = this.newTitle.trim();
    if (!t || this.saving()) return;
    this.saving.set(true);
    this.svc.create({ taskItemId: this.taskId(), title: t }).subscribe({
      next: () => { this.newTitle = ''; this.adding.set(false); this.saving.set(false); this.changed.emit(); },
      error: () => this.saving.set(false),
    });
  }
}
