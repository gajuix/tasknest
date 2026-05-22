import {
  ChangeDetectionStrategy, ChangeDetectorRef, Component, DestroyRef,
  OnInit, ViewChild, inject, signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { HttpClient } from '@angular/common/http';
import { finalize } from 'rxjs';
import { LucideX, LucideUser, LucideSend, LucideChevronDown } from '@lucide/angular';
import { AvatarComponent } from '../../../shared/components/avatar/avatar.component';
import { TimeAgoPipe } from '../../../shared/pipes/time-ago.pipe';
import { MentionInputComponent } from '../../../shared/components/mention-input/mention-input.component';
import { SubtaskListComponent } from './subtask-list.component';
import { AttachmentsWidgetComponent } from './attachments-widget.component';
import { TimeEntryWidgetComponent } from './time-entry-widget.component';
import { ApiConfig } from '../../../core/http/api-config';
import { CommentsService } from '../../../features/tasks/comments.service';
import { BoardsService } from '../boards.service';
import { ClickOutsideDirective } from '../../../shared/directives/click-outside.directive';
import { ProjectMemberDto, TaskDetailDto, CommentDto, UpdateTaskDto } from '../../../shared/types/api-types';
import { TaskPriority } from '../../../shared/types/enums';

export interface TaskDetailDialogData { taskId: string; }

// Bug 3b: backend enum = Low | Normal | High | Urgent (Critical değil)
const PRIORITY_LABELS: Record<string, string> = {
  Low: 'Düşük', Normal: 'Normal', High: 'Yüksek', Urgent: 'Kritik',
};

@Component({
  selector: 'tn-task-detail-dialog',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    FormsModule, AvatarComponent, TimeAgoPipe, MentionInputComponent,
    SubtaskListComponent, AttachmentsWidgetComponent, TimeEntryWidgetComponent,
    LucideX, LucideUser, LucideSend, LucideChevronDown,
    ClickOutsideDirective,
  ],
  template: `
    <!-- Dialog kapsayıcı -->
    <div class="td-root">
      <!-- Başlık çubuğu -->
      <div class="td-topbar">
        @if (editingTitle()) {
          <input
            class="td-title-input"
            [(ngModel)]="titleDraft"
            (blur)="saveTitle()"
            (keydown.enter)="saveTitle()"
            (keydown.escape)="editingTitle.set(false)"
          />
        } @else {
          <h2 class="td-title" (click)="startEditTitle()">{{ task()?.title }}</h2>
        }
        <button class="td-close" (click)="close()" aria-label="Kapat">
          <svg lucideX [size]="18" />
        </button>
      </div>

      @if (loading()) {
        <div class="td-body td-loading">
          <div class="skeleton" style="height:60px;margin-bottom:12px;"></div>
          <div class="skeleton" style="height:120px;margin-bottom:12px;"></div>
          <div class="skeleton" style="height:200px;"></div>
        </div>
      } @else if (task()) {
        <div class="td-body">
          <!-- Sol kolon -->
          <div class="td-left">
            <!-- Açıklama -->
            <div class="td-section">
              <div class="td-section-label">Açıklama</div>
              @if (editingDesc()) {
                <textarea
                  class="input"
                  rows="4"
                  [(ngModel)]="descDraft"
                  (blur)="saveDesc()"
                  (keydown.escape)="editingDesc.set(false)"
                  style="font-size:14px;"
                ></textarea>
              } @else {
                <p
                  class="td-desc"
                  (click)="startEditDesc()"
                  [class.td-desc-placeholder]="!task()!.description"
                >
                  {{ task()!.description || 'Açıklama eklemek için tıkla...' }}
                </p>
              }
            </div>

            <!-- Alt görevler -->
            <div class="td-section">
              <tn-subtask-list
                [subtasks]="task()!.subtasks"
                [taskId]="task()!.id"
                (changed)="reloadTask()"
              />
            </div>

            <!-- Yorumlar -->
            <div class="td-section">
              <div class="td-section-label">
                Yorumlar
                @if (task()!.comments?.length) {
                  <span class="badge">{{ task()!.comments.length }}</span>
                }
              </div>

              <!-- Yorum listesi -->
              <div class="td-comments">
                @for (c of comments(); track c.id) {
                  <div class="comment-item">
                    <tn-avatar
                      [user]="{ firstName: c.authorFirstName, lastName: c.authorLastName, avatarUrl: c.authorAvatarUrl }"
                      [size]="28"
                    />
                    <div class="comment-body">
                      <div class="comment-meta">
                        <strong>{{ c.authorFirstName }} {{ c.authorLastName }}</strong>
                        <span class="comment-time">{{ c.createdAt | timeAgo }}</span>
                      </div>
                      <p class="comment-text">{{ c.body }}</p>
                    </div>
                  </div>
                } @empty {
                  <p class="td-empty-comments">Henüz yorum yok.</p>
                }
              </div>

              <!-- Yorum giriş alanı -->
              <div class="comment-input-area">
                <tn-mention-input
                  [projectId]="task()!.projectId"
                  placeholder="Yorum yaz... @mention için @ kullan. Ctrl+Enter ile gönder."
                  (valueChange)="commentDraft = $event"
                  (submit)="submitComment($event)"
                />
                <button
                  class="btn btn-primary btn-sm"
                  style="margin-top:6px;"
                  (click)="submitCommentFromInput()"
                  [disabled]="submittingComment()"
                >
                  <svg lucideSend [size]="13" />
                  {{ submittingComment() ? '...' : 'Gönder' }}
                </button>
              </div>
            </div>
          </div>

          <!-- Sağ kolon -->
          <div class="td-right">
            <!-- Atanan(lar) -->
            <div class="td-field" style="position:relative;">
              <div class="td-field-label">Atanan</div>

              <!-- Mevcut atananlar — avatar stack -->
              <div class="assignee-list" (click)="toggleAssigneePicker()">
                @if ((task()!.assignees ?? []).length) {
                  <div class="avatar-stack">
                    @for (a of (task()!.assignees ?? []).slice(0, 4); track a.userId) {
                      <tn-avatar [user]="{ firstName: a.firstName, lastName: a.lastName, avatarUrl: a.avatarUrl }"
                                 [size]="24" class="stacked-avatar" />
                    }
                    @if ((task()!.assignees ?? []).length > 4) {
                      <span class="avatar-more">+{{ (task()!.assignees ?? []).length - 4 }}</span>
                    }
                  </div>
                  <span class="assignee-names">
                    {{ (task()!.assignees ?? [])[0].firstName }}
                    @if ((task()!.assignees ?? []).length > 1) {
                      <span style="color:var(--text-tertiary)"> +{{ (task()!.assignees ?? []).length - 1 }}</span>
                    }
                  </span>
                } @else {
                  <svg lucideUser [size]="13" style="color:var(--text-tertiary);" />
                  <span style="color:var(--text-tertiary);font-size:13px;">Atanmamış</span>
                }
                <svg lucideChevronDown [size]="12" style="margin-left:auto;color:var(--text-tertiary);" />
              </div>

              @if (showAssigneePicker()) {
                <div class="assignee-dropdown" tnClickOutside (clickOutside)="closeAndSave()">
                  <div style="padding:6px 10px 4px;font-size:11px;color:var(--text-tertiary);font-weight:600;letter-spacing:0.05em;text-transform:uppercase;">
                    Seç (birden fazla seçilebilir)
                  </div>
                  <!-- Kimseyi seçme butonu -->
                  <button class="assignee-option" (click)="clearAll()">
                    <svg lucideUser [size]="16" style="color:var(--text-tertiary);" />
                    <span style="color:var(--text-tertiary)">Kimseyi kaldır</span>
                  </button>
                  <div style="height:1px;background:var(--border-subtle);margin:2px 0;"></div>
                  @for (m of projectMembers(); track m.userId) {
                    <button class="assignee-option"
                            [class.active]="isSelected(m.userId)"
                            (click)="toggleMember(m)">
                      <tn-avatar [user]="{ firstName: m.firstName, lastName: m.lastName, avatarUrl: m.avatarUrl }" [size]="22" />
                      <span>{{ m.firstName }} {{ m.lastName }}</span>
                      @if (isSelected(m.userId)) {
                        <span style="margin-left:auto;color:var(--accent);font-size:13px;">✓</span>
                      }
                    </button>
                  }
                  @if (!projectMembers().length) {
                    <p style="padding:8px 12px;font-size:12px;color:var(--text-tertiary);margin:0;">Üye yükleniyor...</p>
                  }
                  <!-- Kaydet butonu -->
                  <div style="padding:6px 8px;border-top:1px solid var(--border-subtle);">
                    <button class="btn btn-primary btn-sm" style="width:100%;justify-content:center;"
                            (click)="saveAssignees()">
                      Kaydet ({{ selectedAssigneeIds().length }} kişi)
                    </button>
                  </div>
                </div>
              }
            </div>

            <!-- Bitiş tarihi -->
            <div class="td-field">
              <div class="td-field-label">Bitiş tarihi</div>
              <input
                type="date"
                class="td-date-input"
                [value]="dueDateValue()"
                (change)="onDueDateChange($event)"
              />
            </div>

            <!-- Öncelik -->
            <div class="td-field">
              <div class="td-field-label">Öncelik</div>
              <!-- [ngModel] yerine [value] kullanıldığında option render timing sorunu yaşanır -->
              <select class="td-select"
                      [ngModel]="task()!.priority"
                      (ngModelChange)="onPrioritySelect($event)">
                @for (p of priorities; track p) {
                  <option [value]="p">{{ PRIORITY_LABELS[p] }}</option>
                }
              </select>
            </div>

            <!-- Etiketler -->
            @if (task()!.labels?.length) {
              <div class="td-field">
                <div class="td-field-label">Etiketler</div>
                <div class="td-labels">
                  @for (l of task()!.labels; track l.id) {
                    <span class="td-label"
                          [style.background]="l.color + '22'"
                          [style.color]="l.color"
                          [style.border]="'1px solid ' + l.color + '66'">
                      {{ l.name }}
                    </span>
                  }
                </div>
              </div>
            }

            <!-- Zaman takibi -->
            <tn-time-entry-widget [taskId]="task()!.id" />

            <!-- Ekler -->
            <tn-attachments-widget
              [taskId]="task()!.id"
              [attachments]="task()!.attachments ?? []"
              (changed)="reloadTask()"
            />
          </div>
        </div>
      }
    </div>
  `,
  styles: [`
    .td-root {
      display: flex;
      flex-direction: column;
      height: 90vh;
      max-height: 90vh;
      overflow: hidden;
      background: var(--bg-card);
      border-radius: var(--radius-lg);
    }

    /* Top bar */
    .td-topbar {
      display: flex;
      align-items: flex-start;
      gap: var(--space-3);
      padding: var(--space-5) var(--space-6) var(--space-4);
      border-bottom: 1px solid var(--border-default);
      flex-shrink: 0;
    }

    .td-title {
      flex: 1;
      font-size: var(--text-xl);
      font-weight: 600;
      color: var(--text-primary);
      margin: 0;
      letter-spacing: -0.01em;
      cursor: pointer;
      &:hover { color: var(--accent); }
    }

    .td-title-input {
      flex: 1;
      font-size: var(--text-xl);
      font-weight: 600;
      padding: 2px 6px;
      border: 1px solid var(--accent);
      border-radius: var(--radius-sm);
      outline: none;
    }

    .td-close {
      background: none; border: none; cursor: pointer;
      color: var(--text-tertiary); padding: 4px;
      border-radius: var(--radius-sm);
      flex-shrink: 0;
      margin-top: 2px;
      transition: color 120ms, background 120ms;
      &:hover { color: var(--text-primary); background: var(--bg-muted); }
    }

    /* Body */
    .td-body {
      display: grid;
      grid-template-columns: 1fr 200px;
      gap: 0;
      overflow: hidden;
      flex: 1;
    }

    .td-loading { padding: var(--space-6); grid-template-columns: 1fr; }

    .td-left {
      overflow-y: auto;
      padding: var(--space-5) var(--space-6);
      display: flex;
      flex-direction: column;
      gap: var(--space-6);
    }

    .td-right {
      overflow-y: auto;
      padding: var(--space-5) var(--space-4);
      border-left: 1px solid var(--border-default);
      display: flex;
      flex-direction: column;
      gap: var(--space-5);
      background: var(--bg-subtle);
    }

    /* Sections */
    .td-section { display: flex; flex-direction: column; gap: var(--space-3); }

    .td-section-label {
      font-size: 12px;
      font-weight: 600;
      text-transform: uppercase;
      letter-spacing: 0.05em;
      color: var(--text-secondary);
      display: flex;
      align-items: center;
      gap: 6px;
    }

    .td-desc {
      font-size: 14px;
      color: var(--text-primary);
      line-height: 1.6;
      margin: 0;
      cursor: pointer;
      padding: var(--space-2);
      border-radius: var(--radius-md);
      border: 1px solid transparent;
      &:hover { border-color: var(--border-default); background: var(--bg-subtle); }
    }

    .td-desc-placeholder { color: var(--text-tertiary); font-style: italic; }

    /* Comments */
    .td-comments { display: flex; flex-direction: column; gap: var(--space-3); }

    .comment-item { display: flex; gap: var(--space-2); align-items: flex-start; }

    .comment-body { flex: 1; min-width: 0; }

    .comment-meta {
      display: flex; align-items: center; gap: var(--space-2);
      margin-bottom: 3px;
      font-size: 13px;
    }

    .comment-time { font-size: 11px; color: var(--text-tertiary); }

    .comment-text {
      font-size: 13px;
      color: var(--text-primary);
      margin: 0;
      line-height: 1.5;
      word-break: break-word;
    }

    .td-empty-comments { font-size: 13px; color: var(--text-tertiary); margin: 0; }

    .comment-input-area { display: flex; flex-direction: column; gap: 4px; }

    /* Right column fields */
    .td-field { display: flex; flex-direction: column; gap: 5px; }

    .td-field-label {
      font-size: 11px;
      font-weight: 600;
      text-transform: uppercase;
      letter-spacing: 0.05em;
      color: var(--text-tertiary);
    }

    .td-assignee { display: flex; align-items: center; gap: var(--space-2); font-size: 13px; color: var(--text-primary); }

    .assignee-list {
      display: flex; align-items: center; gap: 6px;
      padding: 5px 8px; cursor: pointer;
      border: 1px solid var(--border-default); border-radius: var(--radius-md);
      background: var(--bg-card); transition: border-color 120ms; min-height: 34px;
      &:hover { border-color: var(--border-strong); }
    }

    .avatar-stack { display: flex; }
    .stacked-avatar { margin-left: -6px; border: 2px solid var(--bg-card); border-radius: 50%; }
    .stacked-avatar:first-child { margin-left: 0; }
    .avatar-more {
      width: 24px; height: 24px; border-radius: 50%;
      background: var(--bg-muted); border: 2px solid var(--bg-card);
      font-size: 10px; font-weight: 600; color: var(--text-secondary);
      display: flex; align-items: center; justify-content: center;
      margin-left: -6px;
    }
    .assignee-names { font-size: 13px; color: var(--text-primary); }

    .assignee-dropdown {
      position: absolute; top: calc(100% + 4px); left: 0; right: 0;
      background: var(--bg-card); border: 1px solid var(--border-default);
      border-radius: var(--radius-md); box-shadow: var(--shadow-md);
      z-index: var(--z-dropdown); max-height: 200px; overflow-y: auto;
    }

    .assignee-option {
      display: flex; align-items: center; gap: 8px;
      width: 100%; padding: 7px 10px;
      background: none; border: none; cursor: pointer; font-size: 13px;
      color: var(--text-primary); text-align: left; transition: background 120ms;
      &:hover { background: var(--bg-subtle); }
      &.active { background: var(--accent-subtle); color: var(--accent); }
    }

    .td-field-empty { display: flex; align-items: center; gap: 4px; font-size: 13px; color: var(--text-tertiary); }

    .td-date-input {
      font-size: 13px;
      padding: 4px 8px;
      border: 1px solid var(--border-default);
      border-radius: var(--radius-md);
      color: var(--text-primary);
      background: var(--bg-card);
      cursor: pointer;
      &:focus { outline: none; border-color: var(--accent); }
    }

    .td-select {
      font-size: 13px;
      padding: 4px 8px;
      border: 1px solid var(--border-default);
      border-radius: var(--radius-md);
      color: var(--text-primary);
      background: var(--bg-card);
      cursor: pointer;
      &:focus { outline: none; border-color: var(--accent); }
    }

    .td-labels { display: flex; flex-wrap: wrap; gap: 4px; }
    .td-label {
      font-size: 11px; font-weight: 500;
      padding: 2px 6px;
      border-radius: var(--radius-sm);
    }
  `],
})
export class TaskDetailDialogComponent implements OnInit {
  private data          = inject<TaskDetailDialogData>(MAT_DIALOG_DATA);
  private dialogRef     = inject(MatDialogRef<TaskDetailDialogComponent>);
  private http          = inject(HttpClient);
  private api           = inject(ApiConfig);
  private commentSvc    = inject(CommentsService);
  private boardsService = inject(BoardsService);
  private destroyRef    = inject(DestroyRef);
  private cdr           = inject(ChangeDetectorRef);

  // Bug 1: ViewChild ile MentionInput'a erişim (clear için)
  @ViewChild(MentionInputComponent) private mentionComp?: MentionInputComponent;

  protected task              = signal<TaskDetailDto | null>(null);
  protected comments          = signal<CommentDto[]>([]);
  protected loading           = signal(true);
  protected editingTitle      = signal(false);
  protected editingDesc       = signal(false);
  protected submittingComment = signal(false);

  protected titleDraft   = '';
  protected descDraft    = '';
  protected commentDraft = ''; // Bug 1: (valueChange) ile senkronize edilir

  // Assignee picker state
  protected showAssigneePicker   = signal(false);
  protected projectMembers       = signal<ProjectMemberDto[]>([]);
  protected selectedAssigneeIds  = signal<string[]>([]);

  // Bug 3b: 'Critical' → 'Urgent' (backend enum değeri)
  protected readonly priorities      = ['Low', 'Normal', 'High', 'Urgent'];
  protected readonly PRIORITY_LABELS = PRIORITY_LABELS;

  ngOnInit(): void {
    this.reloadTask();
  }

  protected reloadTask(): void {
    this.loading.set(true);
    this.http
      .get<TaskDetailDto>(`${this.api.baseUrl}/api/tasks/${this.data.taskId}`)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: t => {
          this.task.set(t);
          this.comments.set(t.comments ?? []);
          this.loading.set(false);
        },
        error: () => this.loading.set(false),
      });
  }

  protected close(): void { this.dialogRef.close(); }

  // ── Title editing ────────────────────────────────────────────────────────

  protected startEditTitle(): void {
    this.titleDraft = this.task()!.title;
    this.editingTitle.set(true);
  }

  protected saveTitle(): void {
    const t = this.task();
    if (!t || !this.titleDraft.trim() || this.titleDraft === t.title) {
      this.editingTitle.set(false); return;
    }
    this.patch({ title: this.titleDraft.trim(), description: t.description ?? '', priority: t.priority, dueDate: this.toUtcIso(t.dueDate), estimatedMinutes: t.estimatedMinutes });
    this.editingTitle.set(false);
  }

  // ── Description editing ──────────────────────────────────────────────────

  protected startEditDesc(): void {
    this.descDraft = this.task()!.description ?? '';
    this.editingDesc.set(true);
  }

  protected saveDesc(): void {
    const t = this.task();
    if (!t) { this.editingDesc.set(false); return; }
    if (this.descDraft !== (t.description ?? '')) {
      this.patch({ title: t.title, description: this.descDraft, priority: t.priority, dueDate: this.toUtcIso(t.dueDate), estimatedMinutes: t.estimatedMinutes });
    }
    this.editingDesc.set(false);
  }

  // ── Priority / Due date ──────────────────────────────────────────────────

  // ngModelChange → doğrudan değer gelir (Event değil string)
  protected onPrioritySelect(priority: string): void {
    const t = this.task();
    if (!t) return;
    this.patch({ title: t.title, description: t.description ?? '', priority: priority as TaskPriority, dueDate: this.toUtcIso(t.dueDate), estimatedMinutes: t.estimatedMinutes });
  }

  protected onDueDateChange(e: Event): void {
    const t = this.task();
    if (!t) return;
    const val = (e.target as HTMLInputElement).value;
    // ISO date string (YYYY-MM-DD) UTC midnight olarak parse edilir → toISOString() → "...Z"
    const dueDate = val ? this.toUtcIso(val) : undefined;
    this.patch({ title: t.title, description: t.description ?? '', priority: t.priority, dueDate, estimatedMinutes: t.estimatedMinutes });
  }

  protected dueDateValue = () => this.task()?.dueDate?.substring(0, 10) ?? '';

  // ── Assignee picker ──────────────────────────────────────────────────────

  protected toggleAssigneePicker(): void {
    if (!this.showAssigneePicker()) {
      if (!this.projectMembers().length) this.loadProjectMembers();
      // Picker açılırken mevcut atananları seçili işaretle
      this.selectedAssigneeIds.set(this.task()?.assignees?.map(a => a.userId) ?? []);
    }
    this.showAssigneePicker.set(!this.showAssigneePicker());
  }

  protected isSelected(userId: string): boolean {
    return this.selectedAssigneeIds().includes(userId);
  }

  protected toggleMember(member: ProjectMemberDto): void {
    const ids = this.selectedAssigneeIds();
    if (ids.includes(member.userId)) {
      this.selectedAssigneeIds.set(ids.filter(id => id !== member.userId));
    } else {
      this.selectedAssigneeIds.set([...ids, member.userId]);
    }
  }

  protected clearAll(): void {
    this.selectedAssigneeIds.set([]);
  }

  protected closeAndSave(): void {
    this.saveAssignees();
  }

  protected saveAssignees(): void {
    const ids = this.selectedAssigneeIds();
    this.showAssigneePicker.set(false);

    this.http.put<TaskDetailDto>(
      `${this.api.baseUrl}/api/tasks/${this.data.taskId}/assignees`,
      { assigneeUserIds: ids }
    ).pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(updated => {
        // Güncel assignees listesini local olarak da oluştur (backend response'u beklemeden)
        const members = this.projectMembers();
        const assignees = ids.map(id => {
          const m = members.find(p => p.userId === id);
          return m ? { userId: m.userId, firstName: m.firstName, lastName: m.lastName, avatarUrl: m.avatarUrl } : null;
        }).filter(Boolean) as import('../../../shared/types/api-types').AssigneeDto[];

        this.task.update(prev => prev ? { ...prev, ...updated, assignees } : prev);
        this.boardsService.applyTaskUpdated({ ...updated, assignees } as any);
      });
  }

  private loadProjectMembers(): void {
    const projectId = this.task()?.projectId;
    if (!projectId) return;
    this.http.get<{ members: ProjectMemberDto[] }>(
      `${this.api.baseUrl}/api/projects/${projectId}`
    ).pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(res => this.projectMembers.set((res as any).members ?? []));
  }

  // ── Comment ──────────────────────────────────────────────────────────────

  protected submitComment(body: string): void {
    if (!body.trim() || this.submittingComment()) return;
    this.submittingComment.set(true);
    this.commentSvc.create({ taskItemId: this.data.taskId, body: body.trim() })
      .pipe(
        finalize(() => this.submittingComment.set(false)),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe({
        next: c => {
          this.comments.update(list => [...list, c]);
          // Bug 1: mentionComp ViewChild ile textarea temizle
          this.commentDraft = '';
          this.cdr.markForCheck();
          this.mentionComp?.clear();
        },
      });
  }

  // Bug 1: (valueChange) ile senkronize edilen commentDraft'ı kullan
  protected submitCommentFromInput(): void {
    if (this.commentDraft.trim()) this.submitComment(this.commentDraft);
  }

  // ── Helpers ──────────────────────────────────────────────────────────────

  /** Herhangi bir tarih string'ini UTC ISO 8601 formatına dönüştürür ("...Z" suffix). */
  private toUtcIso(date: string | null | undefined): string | undefined {
    if (!date) return undefined;
    const d = new Date(date);
    return isNaN(d.getTime()) ? undefined : d.toISOString();
  }

  private patch(dto: UpdateTaskDto): void {
    this.http
      .put<TaskDetailDto>(`${this.api.baseUrl}/api/tasks/${this.data.taskId}`, dto)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(updated => {
        this.task.update(t => t ? { ...t, ...updated } : t);
        // Bug 3a: board state'i de güncelle (task card'da stale olmaz)
        this.boardsService.applyTaskUpdated(updated as any);
      });
  }
}
