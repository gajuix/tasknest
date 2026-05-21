import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { finalize } from 'rxjs';
import { WorkspacesService } from '../workspaces.service';

const PRESET_COLORS = [
  '#94A3B8', '#EF4444', '#F97316', '#EAB308',
  '#22C55E', '#14B8A6', '#3B82F6', '#8B5CF6',
];

@Component({
  selector: 'tn-create-workspace-dialog',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule],
  template: `
    <div class="modal" style="max-width: 480px;">
      <h2 class="card-title" style="margin-bottom: 20px;">Yeni çalışma alanı</h2>

      <form [formGroup]="form" (ngSubmit)="onSubmit()">
        <div class="form-group">
          <label class="input-label" for="ws-name">Ad *</label>
          <input id="ws-name" type="text" class="input"
                 [class.has-error]="isInvalid('name')"
                 formControlName="name"
                 placeholder="Örn: Mühendislik" />
          @if (isInvalid('name')) {
            <p class="input-error">Çalışma alanı adı en az 2 karakter olmalıdır.</p>
          }
        </div>

        <div class="form-group">
          <label class="input-label" for="ws-desc">Açıklama</label>
          <textarea id="ws-desc" class="input" formControlName="description"
                    placeholder="Opsiyonel" rows="2"></textarea>
        </div>

        <div class="form-group">
          <label class="input-label">Renk</label>
          <div class="color-swatches">
            @for (c of presetColors; track c) {
              <button type="button" class="color-swatch"
                      [style.background]="c"
                      [class.selected]="form.controls.color.value === c"
                      (click)="form.controls.color.setValue(c)"
                      [attr.aria-label]="c">
              </button>
            }
          </div>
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
  styles: [`
    .color-swatches { display: flex; gap: 8px; flex-wrap: wrap; }
    .color-swatch {
      width: 24px; height: 24px;
      border-radius: 50%;
      border: 2px solid transparent;
      cursor: pointer;
      transition: transform 120ms;
      &:hover { transform: scale(1.15); }
      &.selected { border-color: var(--text-primary); outline: 2px solid white; outline-offset: -3px; }
    }
  `],
})
export class CreateWorkspaceDialogComponent {
  private fb              = inject(FormBuilder);
  private workspacesService = inject(WorkspacesService);
  private dialogRef       = inject(MatDialogRef<CreateWorkspaceDialogComponent>);

  protected readonly presetColors = PRESET_COLORS;
  protected readonly loading      = signal(false);
  protected readonly serverError  = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    name:        ['', [Validators.required, Validators.minLength(2), Validators.maxLength(100)]],
    description: [''],
    color:       [PRESET_COLORS[6]], // blue varsayılan
  });

  isInvalid(field: keyof typeof this.form.controls): boolean {
    return this.form.controls[field].invalid && this.form.controls[field].touched;
  }

  onSubmit(): void {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }

    const val = this.form.getRawValue();
    this.loading.set(true);
    this.serverError.set(null);

    this.workspacesService.create({
      name: val.name.trim(),
      description: val.description || undefined,
      color: val.color,
    }).pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next:  ws    => this.dialogRef.close(ws),
        error: (err) => this.serverError.set(err?.message ?? 'Oluşturulamadı.'),
      });
  }

  cancel(): void { this.dialogRef.close(null); }
}
