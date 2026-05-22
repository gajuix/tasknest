import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { finalize } from 'rxjs';
import { WorkspacesService } from '../workspaces.service';
import { UsersService } from '../../users/users.service';
import { AvatarComponent } from '../../../shared/components/avatar/avatar.component';
import { UserDto } from '../../../shared/types/api-types';

@Component({
  selector: 'tn-add-workspace-member-dialog',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, AvatarComponent],
  template: `
    <div class="modal" style="max-width:480px;">
      <h2 class="card-title" style="margin-bottom:20px;">Workspace'e üye ekle</h2>

      <!-- Kullanıcı arama -->
      <div class="form-group">
        <label class="input-label">Kullanıcı ara</label>
        <input class="input" type="text" placeholder="İsim veya e-posta..."
               [(ngModel)]="searchQuery" (input)="filterUsers()" />
      </div>

      <!-- Kullanıcı listesi -->
      <div class="user-list">
        @for (u of filtered(); track u.id) {
          <button class="user-row" type="button"
                  [class.selected]="selectedUserId() === u.id"
                  (click)="selectedUserId.set(u.id)">
            <tn-avatar [user]="u" [size]="28" />
            <div>
              <div style="font-size:13px;font-weight:500;">{{ u.firstName }} {{ u.lastName }}</div>
              <div style="font-size:12px;color:var(--text-tertiary);">{{ u.email }}</div>
            </div>
            @if (selectedUserId() === u.id) {
              <span style="margin-left:auto;color:var(--accent);font-size:12px;">✓</span>
            }
          </button>
        }
        @if (!filtered().length) {
          <p style="color:var(--text-tertiary);font-size:13px;padding:8px 0;">Kullanıcı bulunamadı.</p>
        }
      </div>

      <!-- Rol seçimi -->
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
                [disabled]="!selectedUserId() || loading()"
                (click)="submit()">
          {{ loading() ? 'Ekleniyor...' : 'Ekle' }}
        </button>
      </div>
    </div>
  `,
  styles: [`
    .user-list { max-height:200px; overflow-y:auto; border:1px solid var(--border-default); border-radius:var(--radius-md); }
    .user-row {
      display:flex; align-items:center; gap:8px;
      width:100%; padding:8px 12px; background:none; border:none;
      cursor:pointer; text-align:left; transition:background 120ms;
      &:hover { background:var(--bg-subtle); }
      &.selected { background:var(--accent-subtle); }
    }
  `],
})
export class AddWorkspaceMemberDialogComponent implements OnInit {
  private data          = inject<{ workspaceId: string; existingMemberIds: string[] }>(MAT_DIALOG_DATA);
  private dialogRef     = inject(MatDialogRef<AddWorkspaceMemberDialogComponent>);
  private workspaceSvc  = inject(WorkspacesService);
  private usersSvc      = inject(UsersService);
  private destroyRef    = inject(DestroyRef);

  protected selectedUserId = signal<string | null>(null);
  protected selectedRole   = 'Member';
  protected searchQuery    = '';
  protected loading        = signal(false);
  protected serverError    = signal<string | null>(null);
  protected filtered       = signal<UserDto[]>([]);

  private allUsers: UserDto[] = [];

  ngOnInit(): void {
    this.usersSvc.loadAll()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(users => {
        // Zaten workspace member'ı olanları çıkar
        this.allUsers = users.filter(u => !this.data.existingMemberIds.includes(u.id));
        this.filtered.set(this.allUsers);
      });
  }

  protected filterUsers(): void {
    const q = this.searchQuery.toLowerCase();
    this.filtered.set(!q ? this.allUsers : this.allUsers.filter(u =>
      u.firstName.toLowerCase().includes(q) ||
      u.lastName.toLowerCase().includes(q) ||
      u.email.toLowerCase().includes(q)
    ));
  }

  protected submit(): void {
    if (!this.selectedUserId()) return;
    this.loading.set(true);
    this.serverError.set(null);
    this.workspaceSvc.addMember(this.data.workspaceId, {
      userId: this.selectedUserId()!,
      role: this.selectedRole as any,
    }).pipe(finalize(() => this.loading.set(false)), takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: () => this.dialogRef.close(true), error: err => this.serverError.set(err?.message ?? 'Eklenemedi.') });
  }

  cancel(): void { this.dialogRef.close(false); }
}
