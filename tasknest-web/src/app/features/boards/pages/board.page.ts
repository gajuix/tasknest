import {
  ChangeDetectionStrategy, Component, DestroyRef,
  OnInit, OnDestroy, computed, inject, signal,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { CdkDropListGroup } from '@angular/cdk/drag-drop';
import { MatDialog } from '@angular/material/dialog';
import { LucidePlus, LucideSettings } from '@lucide/angular';
import { BoardsService } from '../boards.service';
import { BoardRealtimeService } from '../board-realtime.service';
import { BoardListColumnComponent } from '../components/board-list-column.component';
import { CreateListDialogComponent } from '../components/create-list-dialog.component';
import { TaskDetailDialogComponent } from '../components/task-detail-dialog.component';
import { PageHeaderComponent } from '../../../shared/components/page-header/page-header.component';

@Component({
  selector: 'tn-board-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CdkDropListGroup,
    BoardListColumnComponent,
    PageHeaderComponent,
    LucidePlus, LucideSettings,
  ],
  template: `
    <div class="board-root">
      <!-- Sayfa başlığı -->
      <tn-page-header [title]="board()?.name ?? 'Board'" [subtitle]="null">
        <button class="btn btn-secondary btn-sm" aria-label="Board ayarları">
          <svg lucideSettings [size]="14" />
        </button>
        <button class="btn btn-primary btn-sm" (click)="openCreateList()">
          <svg lucidePlus [size]="14" /> Liste
        </button>
      </tn-page-header>

      <!-- Kanban area -->
      @if (loading()) {
        <div class="board-skeleton">
          @for (_ of [1,2,3]; track $index) {
            <div class="skeleton list-skeleton"></div>
          }
        </div>
      } @else if (board()) {
        <div cdkDropListGroup class="board-lists">
          @for (list of board()!.lists; track list.id) {
            <tn-board-list-column
              [list]="list"
              [connectedTo]="connectedListIds()"
              (taskClick)="onTaskClick($event)"
            />
          }

          @if (!board()!.lists.length) {
            <div class="board-empty">
              <p style="color: var(--text-tertiary); font-size: 14px;">
                Bu board'da henüz liste yok. "Liste" butonu ile ekleyebilirsin.
              </p>
            </div>
          }
        </div>
      }
    </div>
  `,
  styles: [`
    .board-root {
      display: flex;
      flex-direction: column;
      height: 100%;
    }

    .board-lists {
      display: flex;
      gap: var(--space-4);
      overflow-x: auto;
      overflow-y: visible;
      padding: 4px 2px var(--space-8);
      min-height: calc(100vh - 220px);
      align-items: flex-start;
    }

    .board-lists::-webkit-scrollbar { height: 6px; }
    .board-lists::-webkit-scrollbar-track { background: transparent; }
    .board-lists::-webkit-scrollbar-thumb {
      background: var(--border-strong);
      border-radius: 3px;
    }

    .board-skeleton {
      display: flex;
      gap: var(--space-4);
      padding: 4px 2px;
    }

    .list-skeleton {
      width: 280px;
      min-width: 280px;
      height: 400px;
      flex-shrink: 0;
    }

    .board-empty {
      padding: var(--space-8);
    }
  `],
})
export class BoardPage implements OnInit, OnDestroy {
  private route          = inject(ActivatedRoute);
  private boardsService  = inject(BoardsService);
  private realtimeService = inject(BoardRealtimeService);
  private dialog         = inject(MatDialog);
  private destroyRef     = inject(DestroyRef);

  private boardId = '';

  // BehaviorSubject'i signal'e çevir — computed() ile kullanılabilir
  protected readonly board = toSignal(this.boardsService.currentBoard$, { initialValue: null });
  protected readonly loading = signal(true);

  protected readonly connectedListIds = computed(() =>
    (this.board()?.lists ?? []).map(l => `list-${l.id}`)
  );

  ngOnInit(): void {
    this.boardId = this.route.snapshot.paramMap.get('boardId')!;
    this.boardsService.clearBoard();

    // Board verisini yükle
    this.boardsService.loadFull(this.boardId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next:  () => this.loading.set(false),
        error: () => this.loading.set(false),
      });

    // SignalR bağlantısı
    this.realtimeService.connect().then(() => {
      this.realtimeService.joinBoard(this.boardId);
    });

    // SignalR event'lerini dinle
    this.realtimeService.taskCreated$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(task => this.boardsService.applyTaskCreated(task));

    this.realtimeService.taskUpdated$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(task => this.boardsService.applyTaskUpdated(task));

    this.realtimeService.taskMoved$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(ev => this.boardsService.applyTaskMoved(ev));

    this.realtimeService.taskDeleted$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(id => this.boardsService.applyTaskDeleted(id));

    this.realtimeService.listCreated$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(list => this.boardsService.applyListCreated(list));

    this.realtimeService.listDeleted$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(id => this.boardsService.applyListDeleted(id));

    this.realtimeService.commentAdded$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(comment => this.boardsService.applyCommentAdded(comment.taskItemId));
  }

  async ngOnDestroy(): Promise<void> {
    await this.realtimeService.leaveBoard(this.boardId);
  }

  protected onTaskClick(taskId: string): void {
    this.dialog.open(TaskDetailDialogComponent, {
      data: { taskId },
      width: '80vw',
      maxWidth: '900px',
      maxHeight: '90vh',
      panelClass: 'task-detail-panel',
    });
  }

  protected openCreateList(): void {
    this.dialog
      .open(CreateListDialogComponent, { width: '400px', data: { boardId: this.boardId } })
      .afterClosed()
      .subscribe();
  }
}
