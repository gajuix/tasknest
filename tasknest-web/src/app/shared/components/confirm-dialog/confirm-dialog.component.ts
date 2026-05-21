import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';

export interface ConfirmDialogData {
  title: string;
  message: string;
  confirmText?: string;
  cancelText?: string;
  danger?: boolean;
}

/** Onay dialogu. MatDialog.open ile açılır, afterClosed() → boolean döner. */
@Component({
  selector: 'tn-confirm-dialog',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="modal" style="max-width: 400px;">
      <h2 class="card-title" style="margin-bottom: 8px;">{{ data.title }}</h2>
      <p style="color: var(--text-secondary); font-size: 14px; margin: 0 0 24px;">
        {{ data.message }}
      </p>
      <div style="display: flex; justify-content: flex-end; gap: 8px;">
        <button class="btn btn-secondary btn-sm" (click)="cancel()">
          {{ data.cancelText ?? 'İptal' }}
        </button>
        <button
          class="btn btn-sm"
          [class.btn-danger]="data.danger"
          [class.btn-primary]="!data.danger"
          (click)="confirm()"
        >
          {{ data.confirmText ?? 'Onayla' }}
        </button>
      </div>
    </div>
  `,
})
export class ConfirmDialogComponent {
  protected data    = inject<ConfirmDialogData>(MAT_DIALOG_DATA);
  private dialogRef = inject(MatDialogRef<ConfirmDialogComponent>);

  confirm() { this.dialogRef.close(true);  }
  cancel()  { this.dialogRef.close(false); }
}
