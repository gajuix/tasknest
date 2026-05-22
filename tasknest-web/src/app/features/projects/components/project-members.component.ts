import {
  ChangeDetectionStrategy, Component, DestroyRef,
  inject, input, output,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialog } from '@angular/material/dialog';
import { LucidePlus, LucideUserMinus } from '@lucide/angular';
import { AvatarComponent } from '../../../shared/components/avatar/avatar.component';
import { TimeAgoPipe } from '../../../shared/pipes/time-ago.pipe';
import { ConfirmDialogComponent } from '../../../shared/components/confirm-dialog/confirm-dialog.component';
import { ProjectsService } from '../projects.service';
import { ToastService } from '../../../shared/components/toast/toast.service';
import { ProjectMemberDto } from '../../../shared/types/api-types';
import { MembershipRole } from '../../../shared/types/enums';
import { AddProjectMemberDialogComponent } from './add-project-member-dialog.component';

@Component({
  selector: 'tn-project-members',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AvatarComponent, TimeAgoPipe, LucidePlus, LucideUserMinus],
  template: `
    <div style="display:flex;justify-content:flex-end;margin-bottom:var(--space-4);">
      @if (isAdmin()) {
        <button class="btn btn-primary btn-sm" (click)="openAdd()">
          <svg lucidePlus [size]="14" /> Üye ekle
        </button>
      }
    </div>

    @if (!members().length) {
      <p style="color:var(--text-tertiary);font-size:14px;padding:16px 0;">Henüz üye yok.</p>
    } @else {
      <table class="table">
        <thead>
          <tr><th>Kullanıcı</th><th>Rol</th><th>Katıldı</th>@if(isAdmin()){<th></th>}</tr>
        </thead>
        <tbody>
          @for (m of members(); track m.userId) {
            <tr>
              <td>
                <div style="display:flex;align-items:center;gap:8px;">
                  <tn-avatar [user]="m" [size]="28" />
                  <div>
                    <div style="font-size:13px;font-weight:500;">{{ m.firstName }} {{ m.lastName }}</div>
                    <div style="font-size:12px;color:var(--text-tertiary);">{{ m.email }}</div>
                  </div>
                </div>
              </td>
              <td>
                @if (isAdmin()) {
                  <select style="font-size:12px;padding:2px 6px;border:1px solid var(--border-default);border-radius:var(--radius-sm);background:var(--bg-card);cursor:pointer;"
                          [value]="m.role" (change)="changeRole(m, $event)">
                    <option value="Admin">Admin</option>
                    <option value="Member">Üye</option>
                  </select>
                } @else {
                  <span class="badge">{{ m.role === 'Admin' ? 'Admin' : 'Üye' }}</span>
                }
              </td>
              <td style="font-size:12px;color:var(--text-tertiary);">{{ m.joinedAt | timeAgo }}</td>
              @if (isAdmin()) {
                <td>
                  <button class="btn btn-ghost btn-sm" style="color:var(--danger);"
                          (click)="removeMember(m)">
                    <svg lucideUserMinus [size]="14" />
                  </button>
                </td>
              }
            </tr>
          }
        </tbody>
      </table>
    }
  `,
})
export class ProjectMembersComponent {
  projectId   = input.required<string>();
  workspaceId = input.required<string>();
  members     = input.required<ProjectMemberDto[]>();
  isAdmin     = input(false);
  changed     = output<void>();

  private svc        = inject(ProjectsService);
  private dialog     = inject(MatDialog);
  private toast      = inject(ToastService);
  private destroyRef = inject(DestroyRef);

  protected openAdd(): void {
    this.dialog
      .open(AddProjectMemberDialogComponent, {
        width: '480px',
        data: {
          projectId: this.projectId(),
          workspaceId: this.workspaceId(),
          existingMemberIds: this.members().map(m => m.userId),
        },
      })
      .afterClosed()
      .subscribe(ok => { if (ok) this.changed.emit(); });
  }

  protected changeRole(member: ProjectMemberDto, e: Event): void {
    const role = (e.target as HTMLSelectElement).value as MembershipRole;
    this.svc.updateMemberRole(this.projectId(), member.userId, { role })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ error: err => this.toast.error(err?.message ?? 'Rol güncellenemedi.') });
  }

  protected removeMember(member: ProjectMemberDto): void {
    this.dialog.open(ConfirmDialogComponent, {
      data: { title: 'Üyeyi çıkar', message: `${member.firstName} ${member.lastName} projeden çıkarılsın mı?`, confirmText: 'Çıkar', danger: true },
    }).afterClosed().subscribe(confirmed => {
      if (!confirmed) return;
      this.svc.removeMember(this.projectId(), member.userId)
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe({ error: err => this.toast.error(err?.message ?? 'Üye çıkarılamadı.') });
      this.changed.emit();
    });
  }
}
