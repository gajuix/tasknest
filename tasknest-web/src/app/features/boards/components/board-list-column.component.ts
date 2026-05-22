import {
  ChangeDetectionStrategy, Component, inject, input, output,
} from '@angular/core';
import {
  CdkDropList, CdkDrag, CdkDragDrop,
  moveItemInArray, transferArrayItem,
} from '@angular/cdk/drag-drop';
import { HttpClient } from '@angular/common/http';
import { LucideMoreHorizontal } from '@lucide/angular';
import { TaskCardComponent } from './task-card.component';
import { AddTaskInlineComponent } from './add-task-inline.component';
import { BoardsService } from '../boards.service';
import { ApiConfig } from '../../../core/http/api-config';
import { ListWithTasksDto, TaskDto } from '../../../shared/types/api-types';

/** Listenin "done" tipi bir liste olup olmadığını ismine bakarak tahmin eder. */
function isDoneList(listName: string): boolean {
  const lower = listName.toLowerCase().trim();
  return ['done', 'bitti', 'tamamlandı', 'tamamlandi', 'completed', 'finish', 'finished', 'closed'].some(w => lower.includes(w));
}

@Component({
  selector: 'tn-board-list-column',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CdkDropList, CdkDrag, TaskCardComponent, AddTaskInlineComponent, LucideMoreHorizontal],
  template: `
    <div class="list-col">
      <!-- Başlık -->
      <div class="list-header">
        <div class="list-header-left">
          <span class="list-name">{{ list().name }}</span>
          <span class="badge list-count">{{ list().tasks.length }}</span>
        </div>
        <button class="btn btn-ghost btn-sm list-menu-btn" aria-label="Liste seçenekleri">
          <svg lucideMoreHorizontal [size]="14" />
        </button>
      </div>

      <!-- Görev drop bölgesi -->
      <div
        cdkDropList
        [id]="'list-' + list().id"
        [cdkDropListData]="list().tasks"
        [cdkDropListConnectedTo]="connectedTo()"
        (cdkDropListDropped)="onDrop($event)"
        class="list-tasks"
      >
        @for (task of list().tasks; track task.id) {
          <tn-task-card
            cdkDrag
            [task]="task"
            (taskClick)="taskClick.emit($event)"
          />
        }

        @if (!list().tasks.length) {
          <div class="list-empty">Henüz görev yok</div>
        }
      </div>

      <!-- Görev ekleme -->
      <tn-add-task-inline [listId]="list().id" />
    </div>
  `,
  styles: [`
    .list-col {
      width: 280px;
      min-width: 280px;
      max-width: 280px;
      display: flex;
      flex-direction: column;
      background: var(--bg-subtle);
      border-radius: var(--radius-md);
      padding: var(--space-3);
      gap: var(--space-2);
      flex-shrink: 0;
    }

    /* Header */
    .list-header {
      display: flex;
      align-items: center;
      justify-content: space-between;
      padding: 2px 0 4px;
    }

    .list-header-left { display: flex; align-items: center; gap: var(--space-2); }

    .list-name {
      font-size: 13px;
      font-weight: 600;
      color: var(--text-primary);
    }

    .list-count { font-size: 11px; }

    .list-menu-btn {
      opacity: 0;
      transition: opacity 120ms;
      padding: 2px 4px;
    }

    .list-col:hover .list-menu-btn { opacity: 1; }

    /* Drop area */
    .list-tasks {
      display: flex;
      flex-direction: column;
      gap: var(--space-2);
      min-height: 48px;
      flex: 1;
    }

    .list-empty {
      font-size: 12px;
      color: var(--text-tertiary);
      text-align: center;
      padding: var(--space-4) 0;
    }

    /* CDK drag visual states */
    :host ::ng-deep .cdk-drag-preview {
      box-shadow: var(--shadow-lg) !important;
      transform: rotate(1.5deg) !important;
      border-radius: var(--radius-md);
    }

    :host ::ng-deep .cdk-drag-placeholder {
      opacity: 0;
    }

    :host ::ng-deep .cdk-drop-list-dragging tn-task-card:not(.cdk-drag-placeholder) {
      transition: transform 250ms cubic-bezier(0, 0, 0.2, 1);
    }
  `],
})
export class BoardListColumnComponent {
  list        = input.required<ListWithTasksDto>();
  connectedTo = input<string[]>([]);

  taskClick   = output<string>();

  private boardsService = inject(BoardsService);
  private http          = inject(HttpClient);
  private api           = inject(ApiConfig);

  protected onDrop(event: CdkDragDrop<TaskDto[]>): void {
    const task = event.previousContainer.data[event.previousIndex];
    const snapshot = this.boardsService.snapshotBoard();
    const crossList = event.previousContainer !== event.container;

    if (!crossList) {
      moveItemInArray(event.container.data, event.previousIndex, event.currentIndex);
    } else {
      transferArrayItem(
        event.previousContainer.data,
        event.container.data,
        event.previousIndex,
        event.currentIndex,
      );
    }

    const newIndex     = event.currentIndex;
    const targetTasks  = event.container.data;
    const afterTaskId  = newIndex > 0 ? targetTasks[newIndex - 1].id : null;
    const targetListId = event.container.id.replace('list-', '');

    this.boardsService.moveTask(task.id, { targetListId, afterTaskId }, snapshot);

    // Done listesine taşındıysa görevi otomatik tamamla
    if (crossList && isDoneList(this.list().name) && !task.isCompleted) {
      this.http.patch<TaskDto>(
        `${this.api.baseUrl}/api/tasks/${task.id}/complete`,
        { isCompleted: true }
      ).subscribe(updated => this.boardsService.applyTaskUpdated(updated));
    }

    // Done dışı listeye taşındıysa tamamlanmış görevi yeniden aç
    if (crossList && !isDoneList(this.list().name) && task.isCompleted) {
      this.http.patch<TaskDto>(
        `${this.api.baseUrl}/api/tasks/${task.id}/complete`,
        { isCompleted: false }
      ).subscribe(updated => this.boardsService.applyTaskUpdated(updated));
    }
  }
}
