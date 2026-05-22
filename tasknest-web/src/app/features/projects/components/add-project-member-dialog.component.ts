import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { finalize } from 'rxjs';
import { ProjectsService } from '../projects.service';
import { WorkspacesService } from '../../workspaces/workspaces.service';
import { AvatarComponent } from '../../../shared/components/avatar/avatar.component';
import { WorkspaceMemberDto } from '../../../shared/types/api-types';

@Component({
  selector: 'tn-add-project-member-dialog',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, AvatarComponent],
  template: `
    <div class="modal" style="max-width:480px;">
      <h2 class="card-title" style="margin-bottom:20px;">Projeye üye ekle</h2>
      <p style="font-size:13px;color:var(--text-secondary);margin-bottom:16px;">
        Yalnızca workspace üyeleri eklenebilir.
      </p>

      <div class="form-group">
        <label class="input-label">Kullanıcı ara</label>
        <input class="input" type="text" placeholder="İsim veya e-posta..."
               [(ngModel)]="searchQuery" (input)="filter()" />
      </div>

      <div class="user-list">
        @for (m of filtered(); track m.userId) {
          <button class="user-row" type="button"
                  [class.selected]="selectedId() === m.userId"
                  (click)="selectedId.set(m.userId)">
            <tn-avatar [user]="{ firstName: m.firstName, lastName: m.lastName, avatarUrl: m.avatarUrl }" [size]="28" />
            <div>
              <div style="font-size:13px;font-weight:500;">{{ m.firstName }} {{ m.lastName }}</div>
              <div style="font-size:12px;color:var(--text-tertiary);">{{ m.email }}</div>
            </div>
            @if (selectedId() === m.userId) {
              <span style="margin-left:auto;color:var(--accent);font-size:12px;">✓</span>
            }
          </button>
        }
        @if (!filtered().length) {
          <p style="color:var(--text-tertiary);font-size:13px;padding:8px;">
            Workspace üyesi bulunamadı.
          </p>
        }
      </div>

      <div class="form-group" style="margin-top:16px;">
        <label class="input-label">Rol</label>
        <select class="input" [(ngModel)]="selectedRole">
          <option value="Admin">Admin</option>
          <option value="Member">Üye</option>
        </select>
      </div>

      @if (serverError()) {
        <p class="input-error" style="margin-bottom:12px;">{{ serverError() }}</p>
      }

      <div style="display:flex;justify-content:flex-end;gap:8px;margin-top:24px;">
        <button class="btn btn-secondary btn-sm" type="button" (click)="cancel()">İptal</button>
        <button class="btn btn-primary btn-sm" type="button"
                [disabled]="!selectedId() || loading()" (click)="submit()">
          {{ loading() ? 'Ekleniyor...' : 'Ekle' }}
        </button>
      </div>
    </div>
  `,
  styles: [`
    .user-list { max-height:200px; overflow-y:auto; border:1px solid var(--border-default); border-radius:var(--radius-md); }
    .user-row {
      display:flex; align-items:center; gap:8px; width:100%; padding:8px 12px;
      background:none; border:none; cursor:pointer; text-align:left; transition:background 120ms;
      &:hover { background:var(--bg-subtle); }
      &.selected { background:var(--accent-subtle); }
    }
  `],
})
export class AddProjectMemberDialogComponent implements OnInit {
  private data       = inject<{ projectId: string; workspaceId: string; existingMemberIds: string[] }>(MAT_DIALOG_DATA);
  private dialogRef  = inject(MatDialogRef<AddProjectMemberDialogComponent>);
  private projectSvc = inject(ProjectsService);
  private wsSvc      = inject(WorkspacesService);
  private destroyRef = inject(DestroyRef);

  protected selectedId   = signal<string | null>(null);
  protected selectedRole = 'Member';
  protected searchQuery  = '';
  protected loading      = signal(false);
  protected serverError  = signal<string | null>(null);
  protected filtered     = signal<WorkspaceMemberDto[]>([]);

  private wsMembers: WorkspaceMemberDto[] = [];

  ngOnInit(): void {
    // Workspace member'larını çek, zaten project member'ı olanları çıkar
    this.wsSvc.loadOne(this.data.workspaceId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(ws => {
        this.wsMembers = ws.members.filter(m => !this.data.existingMemberIds.includes(m.userId));
        this.filtered.set(this.wsMembers);
      });
  }

  protected filter(): void {
    const q = this.searchQuery.toLowerCase();
    this.filtered.set(!q ? this.wsMembers : this.wsMembers.filter(m =>
      m.firstName.toLowerCase().includes(q) || m.lastName.toLowerCase().includes(q) || m.email.toLowerCase().includes(q)
    ));
  }

  protected submit(): void {
    if (!this.selectedId()) return;
    this.loading.set(true);
    this.serverError.set(null);
    this.projectSvc.addMember(this.data.projectId, { userId: this.selectedId()!, role: this.selectedRole as any })
      .pipe(finalize(() => this.loading.set(false)), takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: () => this.dialogRef.close(true), error: err => this.serverError.set(err?.message ?? 'Eklenemedi.') });
  }

  cancel(): void { this.dialogRef.close(false); }
}
