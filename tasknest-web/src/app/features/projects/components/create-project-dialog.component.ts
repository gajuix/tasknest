import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { finalize } from 'rxjs';
import { ProjectsService } from '../projects.service';

@Component({
  selector: 'tn-create-project-dialog',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule],
  template: `
    <div class="modal" style="max-width: 480px;">
      <h2 class="card-title" style="margin-bottom: 20px;">Yeni proje</h2>

      <form [formGroup]="form" (ngSubmit)="onSubmit()">
        <div class="form-group">
          <label class="input-label" for="proj-name">Ad *</label>
          <input id="proj-name" type="text" class="input"
                 [class.has-error]="isInvalid('name')"
                 formControlName="name" placeholder="Örn: Q1 Backend" />
          @if (isInvalid('name')) {
            <p class="input-error">Proje adı en az 2 karakter olmalıdır.</p>
          }
        </div>

        <div class="form-group">
          <label class="input-label" for="proj-desc">Açıklama</label>
          <textarea id="proj-desc" class="input" formControlName="description"
                    placeholder="Opsiyonel" rows="2"></textarea>
        </div>

        <div style="display: grid; grid-template-columns: 1fr 1fr; gap: 12px;">
          <div class="form-group">
            <label class="input-label" for="proj-icon">İkon (emoji)</label>
            <input id="proj-icon" type="text" class="input" formControlName="icon"
                   placeholder="📋" maxlength="4" />
          </div>
          <div class="form-group">
            <label class="input-label" for="proj-color">Renk</label>
            <input id="proj-color" type="color" class="input" formControlName="color"
                   style="height: 38px; padding: 2px 4px; cursor: pointer;" />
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
})
export class CreateProjectDialogComponent {
  private fb             = inject(FormBuilder);
  private projectsService = inject(ProjectsService);
  private dialogRef      = inject(MatDialogRef<CreateProjectDialogComponent>);
  private data           = inject<{ workspaceId: string }>(MAT_DIALOG_DATA);

  protected readonly loading     = signal(false);
  protected readonly serverError = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    name:        ['', [Validators.required, Validators.minLength(2)]],
    description: [''],
    icon:        ['📋'],
    color:       ['#3B82F6'],
  });

  isInvalid(field: keyof typeof this.form.controls): boolean {
    return this.form.controls[field].invalid && this.form.controls[field].touched;
  }

  onSubmit(): void {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }

    const val = this.form.getRawValue();
    this.loading.set(true);
    this.serverError.set(null);

    this.projectsService.create({
      workspaceId: this.data.workspaceId,
      name:        val.name.trim(),
      description: val.description || undefined,
      icon:        val.icon || undefined,
      color:       val.color,
    }).pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next:  p   => this.dialogRef.close(p),
        error: err => this.serverError.set(err?.message ?? 'Oluşturulamadı.'),
      });
  }

  cancel(): void { this.dialogRef.close(null); }
}
