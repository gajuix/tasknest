import {
  ChangeDetectionStrategy, Component, ElementRef, ViewChild,
  inject, input, output, signal,
} from '@angular/core';
import { LucidePaperclip, LucideDownload, LucideTrash2, LucideUpload } from '@lucide/angular';
import { AttachmentsService } from '../../../features/tasks/attachments.service';
import { AttachmentDto } from '../../../shared/types/api-types';

function formatBytes(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
}

@Component({
  selector: 'tn-attachments-widget',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [LucidePaperclip, LucideDownload, LucideTrash2, LucideUpload],
  template: `
    <div class="att-section">
      <div class="att-header">
        <span class="section-label">
          Ekler
          @if (attachments().length) {
            <span class="badge">{{ attachments().length }}</span>
          }
        </span>
      </div>

      <!-- Dosya listesi -->
      @for (att of attachments(); track att.id) {
        <div class="att-item">
          <svg lucidePaperclip [size]="14" class="att-icon" />
          <div class="att-info">
            <span class="att-name">{{ att.fileName }}</span>
            <span class="att-size">{{ formatBytes(att.sizeBytes) }}</span>
          </div>
          <a [href]="att.downloadUrl" target="_blank" class="att-action" aria-label="İndir">
            <svg lucideDownload [size]="13" />
          </a>
          <button class="att-action att-delete" (click)="remove(att)" aria-label="Sil">
            <svg lucideTrash2 [size]="13" />
          </button>
        </div>
      }

      <!-- Upload area -->
      <div
        class="att-upload-area"
        [class.dragging]="dragging()"
        (dragover)="onDragOver($event)"
        (dragleave)="dragging.set(false)"
        (drop)="onDrop($event)"
        (click)="fileInput.click()"
      >
        <svg lucideUpload [size]="16" />
        <span>Tıkla veya dosyayı sürükle</span>
        <span style="font-size:11px; color:var(--text-tertiary)">Maks 25 MB</span>
      </div>
      <input #fileInput type="file" style="display:none" (change)="onFileSelected($event)" />

      <!-- Upload progress -->
      @if (uploadProgress() > 0 && uploadProgress() < 100) {
        <div class="att-progress">
          <div class="att-progress-bar" [style.width.%]="uploadProgress()"></div>
        </div>
      }
    </div>
  `,
  styles: [`
    .att-section { display: flex; flex-direction: column; gap: var(--space-2); }

    .att-header { display: flex; align-items: center; gap: var(--space-2); }

    .section-label {
      font-size: 12px; font-weight: 600; text-transform: uppercase;
      letter-spacing: 0.05em; color: var(--text-secondary);
      display: flex; align-items: center; gap: 6px;
    }

    .att-item {
      display: flex; align-items: center; gap: var(--space-2);
      padding: 4px var(--space-2);
      border-radius: var(--radius-sm);
      transition: background 120ms;
      &:hover { background: var(--bg-subtle); }
      &:hover .att-delete { opacity: 1; }
    }

    .att-icon { color: var(--text-tertiary); flex-shrink: 0; }

    .att-info { flex: 1; min-width: 0; display: flex; flex-direction: column; gap: 1px; }

    .att-name { font-size: 12px; color: var(--text-primary); overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
    .att-size { font-size: 11px; color: var(--text-tertiary); }

    .att-action {
      background: none; border: none; cursor: pointer;
      color: var(--text-tertiary); padding: 3px;
      border-radius: var(--radius-sm);
      transition: color 120ms, background 120ms;
      flex-shrink: 0;
      text-decoration: none;
      display: flex; align-items: center;
      &:hover { color: var(--accent); background: var(--bg-muted); }
    }

    .att-delete { opacity: 0; &:hover { color: var(--danger) !important; } }

    .att-upload-area {
      display: flex; flex-direction: column; align-items: center; gap: 4px;
      padding: var(--space-3) var(--space-2);
      border: 2px dashed var(--border-default);
      border-radius: var(--radius-md);
      cursor: pointer;
      font-size: 12px; color: var(--text-secondary);
      transition: border-color 120ms, background 120ms;
      &:hover, &.dragging { border-color: var(--accent); background: var(--accent-subtle); }
    }

    .att-progress {
      height: 3px; background: var(--bg-muted); border-radius: 2px; overflow: hidden;
    }
    .att-progress-bar {
      height: 100%; background: var(--accent); border-radius: 2px; transition: width 120ms;
    }
  `],
})
export class AttachmentsWidgetComponent {
  taskId      = input.required<string>();
  attachments = input.required<AttachmentDto[]>();
  changed     = output<void>();

  @ViewChild('fileInput') private fileInputRef!: ElementRef<HTMLInputElement>;

  private attSvc = inject(AttachmentsService);

  protected dragging      = signal(false);
  protected uploadProgress = signal(0);
  protected readonly formatBytes = formatBytes;

  protected onDragOver(e: DragEvent): void { e.preventDefault(); this.dragging.set(true); }
  protected onDrop(e: DragEvent): void {
    e.preventDefault(); this.dragging.set(false);
    const file = e.dataTransfer?.files[0];
    if (file) this.upload(file);
  }

  protected onFileSelected(e: Event): void {
    const file = (e.target as HTMLInputElement).files?.[0];
    if (file) this.upload(file);
  }

  protected remove(att: AttachmentDto): void {
    this.attSvc.delete(att.id).subscribe(() => this.changed.emit());
  }

  private upload(file: File): void {
    if (file.size > this.attSvc.maxBytes) { alert('Dosya 25 MB sınırını aşıyor.'); return; }
    if (!this.attSvc.allowedTypes.includes(file.type)) { alert('Bu dosya türü desteklenmiyor.'); return; }

    this.uploadProgress.set(1);
    this.attSvc.upload(this.taskId(), file).subscribe({
      next: ev => {
        this.uploadProgress.set(ev.progress);
        if (ev.result) { this.uploadProgress.set(0); this.changed.emit(); }
      },
      error: () => { this.uploadProgress.set(0); },
    });
  }
}
