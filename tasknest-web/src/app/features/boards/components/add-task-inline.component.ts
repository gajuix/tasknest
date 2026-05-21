import {
  ChangeDetectionStrategy, Component, ElementRef, ViewChild,
  inject, input, output, signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { LucidePlus, LucideX } from '@lucide/angular';
import { BoardsService } from '../boards.service';

@Component({
  selector: 'tn-add-task-inline',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, LucidePlus, LucideX],
  template: `
    @if (isAdding()) {
      <div class="add-task-form">
        <textarea
          #titleInput
          class="input add-task-textarea"
          placeholder="Görev başlığını yazın..."
          [(ngModel)]="title"
          rows="2"
          (keydown.enter)="onEnter($event)"
          (keydown.escape)="cancel()"
        ></textarea>
        <div class="add-task-actions">
          <button class="btn btn-primary btn-sm" (click)="submit()" [disabled]="!title.trim() || saving()">
            {{ saving() ? '...' : 'Ekle' }}
          </button>
          <button class="btn btn-ghost btn-sm" (click)="cancel()">
            <svg lucideX [size]="14" />
          </button>
        </div>
      </div>
    } @else {
      <button class="btn btn-ghost btn-sm add-task-btn" (click)="startAdding()">
        <svg lucidePlus [size]="14" /> Görev ekle
      </button>
    }
  `,
  styles: [`
    .add-task-form { display: flex; flex-direction: column; gap: 6px; padding: 4px 0; }

    .add-task-textarea {
      resize: none;
      font-size: 13px;
      min-height: 56px;
    }

    .add-task-actions { display: flex; align-items: center; gap: 4px; }

    .add-task-btn {
      width: 100%;
      justify-content: flex-start;
      color: var(--text-tertiary);
      font-size: 13px;
      padding: 6px var(--space-2);
      &:hover { color: var(--text-secondary); }
    }
  `],
})
export class AddTaskInlineComponent {
  listId    = input.required<string>();
  taskAdded = output<void>();

  @ViewChild('titleInput') private titleInput?: ElementRef<HTMLTextAreaElement>;

  private boardsService = inject(BoardsService);

  protected isAdding = signal(false);
  protected saving   = signal(false);
  protected title    = '';

  protected startAdding(): void {
    this.isAdding.set(true);
    setTimeout(() => this.titleInput?.nativeElement.focus(), 50);
  }

  protected cancel(): void {
    this.isAdding.set(false);
    this.title = '';
  }

  protected onEnter(event: Event): void {
    event.preventDefault();
    this.submit();
  }

  protected submit(): void {
    const trimmed = this.title.trim();
    if (!trimmed || this.saving()) return;

    this.saving.set(true);
    this.boardsService.createTask(this.listId(), trimmed).subscribe({
      next: () => {
        this.title = '';
        this.saving.set(false);
        this.taskAdded.emit();
        // İstersen formu açık tut: // this.titleInput?.nativeElement.focus();
        this.isAdding.set(false);
      },
      error: () => this.saving.set(false),
    });
  }
}
