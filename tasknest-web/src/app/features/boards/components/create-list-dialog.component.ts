import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { finalize } from 'rxjs';
import { BoardsService } from '../boards.service';

@Component({
  selector: 'tn-create-list-dialog',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule],
  template: `
    <div class="modal" style="max-width: 400px;">
      <h2 class="card-title" style="margin-bottom: 20px;">Yeni liste</h2>

      <form [formGroup]="form" (ngSubmit)="onSubmit()">
        <div class="form-group">
          <label class="input-label" for="list-name">Liste adı *</label>
          <input id="list-name" type="text" class="input"
                 [class.has-error]="form.controls.name.invalid && form.controls.name.touched"
                 formControlName="name" placeholder="Örn: In Review" autofocus />
          @if (form.controls.name.invalid && form.controls.name.touched) {
            <p class="input-error">Liste adı en az 2 karakter olmalıdır.</p>
          }
        </div>

        @if (serverError()) {
          <p class="input-error" style="margin-bottom: 12px;">{{ serverError() }}</p>
        }

        <div style="display: flex; justify-content: flex-end; gap: 8px; margin-top: 24px;">
          <button type="button" class="btn btn-secondary btn-sm" (click)="cancel()">İptal</button>
          <button type="submit" class="btn btn-primary btn-sm" [disabled]="loading()">
            {{ loading() ? 'Oluşturuluyor...' : 'Oluştur' }}
          </button>
        </div>
      </form>
    </div>
  `,
})
export class CreateListDialogComponent {
  private fb            = inject(FormBuilder);
  private boardsService = inject(BoardsService);
  private dialogRef     = inject(MatDialogRef<CreateListDialogComponent>);
  private data          = inject<{ boardId: string }>(MAT_DIALOG_DATA);

  protected readonly loading     = signal(false);
  protected readonly serverError = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(100)]],
  });

  onSubmit(): void {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }

    this.loading.set(true);
    this.serverError.set(null);

    this.boardsService.createList({ boardId: this.data.boardId, name: this.form.getRawValue().name.trim() })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next:  list => this.dialogRef.close(list),
        error: err  => this.serverError.set(err?.message ?? 'Oluşturulamadı.'),
      });
  }

  cancel(): void { this.dialogRef.close(null); }
}
